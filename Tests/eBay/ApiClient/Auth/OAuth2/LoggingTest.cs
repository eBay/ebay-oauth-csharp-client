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
using eBay.ApiClient.Auth.OAuth2.Model;
using log4net.Appender;
using log4net.Config;
using Microsoft.Extensions.Logging;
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
        public void OAuth2Api_DefaultConstructor_LogsToLog4Net()
        {
            CredentialUtil.Load(ConfigPath);
            MemoryAppender appender = ConfigureLog4Net();

            new OAuth2Api().GenerateUserAuthorizationUrl(OAuthEnvironment.PRODUCTION, scopes, "default-ctor");

            Assert.Contains(appender.GetEvents(), e =>
                e.LoggerName == typeof(OAuth2Api).FullName
                && e.Level == log4net.Core.Level.Debug
                && e.RenderedMessage.Contains("default-ctor"));
        }

        [Fact]
        public void OAuth2Api_NullLogger_FallsBackToLog4Net()
        {
            CredentialUtil.Load(ConfigPath);
            MemoryAppender appender = ConfigureLog4Net();

            new OAuth2Api(null).GenerateUserAuthorizationUrl(OAuthEnvironment.PRODUCTION, scopes, "null-logger");

            Assert.Contains(appender.GetEvents(), e => e.RenderedMessage.Contains("null-logger"));
        }

        [Fact]
        public void CredentialUtil_Load_WithoutLogger_LogsToLog4Net()
        {
            MemoryAppender appender = ConfigureLog4Net();

            CredentialUtil.Load(ConfigPath);

            Assert.Contains(appender.GetEvents(), e =>
                e.LoggerName == typeof(CredentialUtil).FullName
                && e.Level == log4net.Core.Level.Info);
        }

        private static MemoryAppender ConfigureLog4Net()
        {
            MemoryAppender appender = new MemoryAppender();
            BasicConfigurator.Configure(log4net.LogManager.GetRepository(typeof(OAuth2Api).Assembly), appender);
            return appender;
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
