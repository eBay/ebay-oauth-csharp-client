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
using System.Collections.Generic;
using System.Net;
using eBay.ApiClient.Auth.OAuth2.Model;
using Microsoft.Extensions.Logging;
using RestSharp;
using Xunit;

namespace eBay.ApiClient.Auth.OAuth2
{
    public class LoggingTest
    {
        private const String ConfigPath = @"../../../ebay-config-sample.yaml";

        private readonly IList<String> scopes = new List<String>()
            {
                "https://api.ebay.com/oauth/api_scope"
            };

        [Fact]
        public void OAuth2Api_CustomLogger_ReceivesLogs()
        {
            CredentialUtil.Load(ConfigPath);
            CapturingLogger<OAuth2Api> logger = new CapturingLogger<OAuth2Api>();

            new OAuth2Api(logger).GenerateUserAuthorizationUrl(OAuthEnvironment.PRODUCTION, scopes, null);

            Assert.Contains(logger.Entries, e => e.Level == LogLevel.Debug && e.Message.StartsWith("Authorization url "));
        }

        [Fact]
        public void CredentialUtil_Load_CustomLogger_ReceivesLogs()
        {
            CapturingLogger<OAuth2Api> logger = new CapturingLogger<OAuth2Api>();

            CredentialUtil.Load(ConfigPath, logger);

            Assert.Contains(logger.Entries, e => e.Level == LogLevel.Information && e.Message == "Loaded configuration for eBay oAuth Token");
        }

        [Fact]
        public void OAuth2Api_WithoutLogger_Works()
        {
            CredentialUtil.Load(ConfigPath);

            Assert.NotNull(new OAuth2Api().GenerateUserAuthorizationUrl(OAuthEnvironment.PRODUCTION, scopes, null));
            Assert.NotNull(new OAuth2Api(null).GenerateUserAuthorizationUrl(OAuthEnvironment.PRODUCTION, scopes, null));
        }

        [Fact]
        public void CredentialUtil_Load_WithoutLogger_Works()
        {
            CredentialUtil.Load(ConfigPath);
            CredentialUtil.Load(ConfigPath, null);

            Assert.NotNull(CredentialUtil.GetCredentials(OAuthEnvironment.PRODUCTION));
        }

        [Fact]
        public void Library_DoesNotReferenceLog4Net()
        {
            Assert.DoesNotContain(typeof(OAuth2Api).Assembly.GetReferencedAssemblies(), a => a.Name == "log4net");
        }

        [Fact]
        public void HandleApiResponse_Error_DoesNotLogSuccess()
        {
            CapturingLogger<OAuth2Api> logger = new CapturingLogger<OAuth2Api>();
            RestResponse response = new RestResponse
            {
                StatusCode = HttpStatusCode.BadRequest,
                Content = "invalid_client"
            };

            new OAuth2Api(logger).HandleApiResponse(response, TokenType.APPLICATION);

            Assert.Contains(logger.Entries, e => e.Level == LogLevel.Error && e.Message.Contains("invalid_client"));
            Assert.DoesNotContain(logger.Entries, e => e.Message.Contains("successfully"));
        }

        [Fact]
        public void HandleApiResponse_Success_LogsSuccess()
        {
            CapturingLogger<OAuth2Api> logger = new CapturingLogger<OAuth2Api>();
            RestResponse response = new RestResponse
            {
                StatusCode = HttpStatusCode.OK,
                Content = "{\"access_token\":\"token\",\"expires_in\":3600}"
            };

            new OAuth2Api(logger).HandleApiResponse(response, TokenType.APPLICATION);

            Assert.Contains(logger.Entries, e => e.Level == LogLevel.Information && e.Message == "Fetched the token successfully from API");
        }

        internal sealed class CapturingLogger<T> : ILogger<T>
        {
            internal readonly List<(LogLevel Level, String Message)> Entries = new List<(LogLevel, String)>();

            public IDisposable BeginScope<TState>(TState state) => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, String> formatter)
            {
                lock (Entries)
                {
                    Entries.Add((logLevel, formatter(state, exception)));
                }
            }
        }
    }
}
