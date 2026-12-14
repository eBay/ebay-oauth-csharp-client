/*
 * *
 *  * Copyright 2019 eBay Inc.
 *  *
 *  * Licensed under the Apache License, Version 2.0 (the "License");
 *  * you may not use this file except in compliance with the License.
 *  * You may obtain a copy of the License at
 *  *
 *  *  http://www.apache.org/licenses/LICENSE-2.0
 *  *
 *  * Unless required by applicable law or agreed to in writing, software
 *  * distributed under the License is distributed on an "AS IS" BASIS,
 *  * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 *  * See the License for the specific language governing permissions and
 *  * limitations under the License.
 *  *
 */

using System;
using System.IO;
using System.Text;
using Xunit;
using YamlDotNet.Core;
using eBay.ApiClient.Auth.OAuth2.Model;

namespace eBay.ApiClient.Auth.OAuth2
{
    public class CredentialUtilTest
    {

        [Fact]
        public void GetCredentials_Success()
        {
            String path = @"../../../ebay-config-sample.yaml";
            CredentialUtil.Load(path);
            CredentialUtil.Credentials credentials = CredentialUtil.GetCredentials(OAuthEnvironment.PRODUCTION);
            Assert.NotNull(credentials);
            Assert.NotNull(credentials.Get(CredentialType.APP_ID));
            Assert.NotNull(credentials.Get(CredentialType.DEV_ID));
            Assert.NotNull(credentials.Get(CredentialType.CERT_ID));
            Assert.NotNull(credentials.Get(CredentialType.REDIRECT_URI));
        }

        // CVE-2026-142212: a self-aliasing node used as a mapping key overflows the stack in
        // YamlDotNet's GetHashCode (unfixed through 18.1.1). Without the guard this test
        // crashes the test host instead of failing.
        [Theory]
        [InlineData("? &a [*a]\n: x\n")]
        [InlineData("&a [*a]: x\n")]
        [InlineData("? &a { k: *a }\n: x\n")]
        [InlineData("api.ebay.com: &a\n    appid: *a\n")]
        public void Load_SelfReferencingAlias_Throws(String yaml)
        {
            Assert.Throws<YamlException>(() => CredentialUtil.Load(Reader(yaml)));
        }

        [Fact]
        public void Load_ForwardAlias_Throws()
        {
            Assert.Throws<YamlException>(() => CredentialUtil.Load(Reader("a: *later\nb: &later x\n")));
        }

        // Unbounded nesting crashed YamlDotNet 13.x with a StackOverflowException; 18.1.1 throws.
        [Fact]
        public void Load_DeeplyNested_ThrowsInsteadOfCrashing()
        {
            String yaml = new String('[', 100000) + new String(']', 100000);
            Assert.ThrowsAny<Exception>(() => CredentialUtil.Load(Reader(yaml)));
        }

        [Fact]
        public void Load_ReusedAnchor_StillSupported()
        {
            String yaml =
                "api.sandbox.ebay.com: &creds\n" +
                "    appid: app\n" +
                "    certid: cert\n" +
                "    devid: dev\n" +
                "    redirecturi: ru\n" +
                "api.ebay.com: *creds\n";

            CredentialUtil.Load(Reader(yaml));

            Assert.Equal("app", CredentialUtil.GetCredentials(OAuthEnvironment.SANDBOX).Get(CredentialType.APP_ID));
            Assert.Equal("app", CredentialUtil.GetCredentials(OAuthEnvironment.PRODUCTION).Get(CredentialType.APP_ID));
        }

        private static StreamReader Reader(String yaml)
        {
            return new StreamReader(new MemoryStream(Encoding.UTF8.GetBytes(yaml)));
        }

    }
}