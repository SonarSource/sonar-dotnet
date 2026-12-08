/*
 * SonarAnalyzer for .NET
 * Copyright (C) SonarSource Sàrl
 * mailto:info AT sonarsource DOT com
 *
 * You can redistribute and/or modify this program under the terms of
 * the Sonar Source-Available License Version 1, as published by SonarSource Sàrl.
 *
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
 * See the Sonar Source-Available License for more details.
 *
 * You should have received a copy of the Sonar Source-Available License
 * along with this program; if not, see https://sonarsource.com/license/ssal/
 */

#if NET

using System.IO;
using SonarAnalyzer.CSharp.Rules;

namespace SonarAnalyzer.Test.Rules
{
    [TestClass]
    public class DatabasePasswordsShouldBeSecureTest
    {
        private readonly VerifierBuilder builder = new VerifierBuilder<DatabasePasswordsShouldBeSecure>();

        public TestContext TestContext { get; set; }

        [TestMethod]
        [DataRow("3.1.11", "3.19.80")]
        [DataRow("5.0.2", "5.21.1")]
        public void DatabasePasswordsShouldBeSecure_CS(string entityFrameworkCoreVersion, string oracleVersion) =>
            builder.AddPaths("DatabasePasswordsShouldBeSecure.cs")
                .WithOptions(LanguageOptions.FromCSharp8)
                .AddReferences(GetReferences(entityFrameworkCoreVersion, oracleVersion))
                .Verify();

        [TestMethod]
        [DataRow("3.1.11", "3.19.80")]
        [DataRow("5.0.2", "5.21.1")]
        public void DatabasePasswordsShouldBeSecure_CS_Latest(string entityFrameworkCoreVersion, string oracleVersion) =>
            builder.AddPaths("DatabasePasswordsShouldBeSecure.Latest.cs")
                .WithOptions(LanguageOptions.CSharpLatest)
                .AddReferences(GetReferences(entityFrameworkCoreVersion, oracleVersion))
                .Verify();

        [TestMethod]
        public void DatabasePasswordsShouldBeSecure_Net5_CS() =>
            builder.AddPaths("DatabasePasswordsShouldBeSecure.Net5.cs")
                .WithOptions(LanguageOptions.FromCSharp8)
                .AddReferences(GetReferences("5.0.2", "5.21.1"))
                .Verify();

        [TestMethod]
        public void DatabasePasswordsShouldBeSecure_NetCore3_CS() =>
            builder.AddPaths("DatabasePasswordsShouldBeSecure.NetCore31.cs")
                .WithOptions(LanguageOptions.FromCSharp8)
                .AddReferences(GetReferences("3.1.11", "3.19.80"))
                .Verify();

        [TestMethod]
        public void DatabasePasswordsShouldBeSecure_CS_OtherProviders() =>
            builder.AddSnippet("""
                using System;
                using Microsoft.EntityFrameworkCore;

                public class OtherProvidersDbContext : DbContext
                {
                    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
                    {
                        var serverVersion = new MySqlServerVersion(new Version(8, 0, 0));
                        optionsBuilder.UseAzureSql("Server=myServerAddress;Database=myDataBase;User Id=myUsername;Password="); // FN https://sonarsource.atlassian.net/browse/NET-4923
                        optionsBuilder.UseMySql("Server=localhost;User Id=root;Password=", serverVersion);                     // FN https://sonarsource.atlassian.net/browse/NET-4923
                    }
                }
                """)
                .WithOptions(LanguageOptions.CSharpLatest)
                .AddReferences(MetadataReferenceFacade.SystemData)
                .AddReferences(MetadataReferenceFacade.SystemComponentModelPrimitives)
                .AddReferences(NuGetMetadataReference.MicrosoftEntityFrameworkCorePackages("9.0.0"))
                .AddReferences(NuGetMetadataReference.MicrosoftEntityFrameworkCoreSqlServer("9.0.0"))
                .AddReferences(NuGetMetadataReference.Package("Pomelo.EntityFrameworkCore.MySql", "9.0.0"))
                .VerifyNoIssues();

        [TestMethod]
        [DataRow(true, "Values")]
        [DataRow(false, "UnexpectedContent")]
        public void DatabasePasswordsShouldBeSecure_CS_WebConfig(bool expectIssues, string folder)
        {
            var webConfigPath = WebConfigPath(folder);
            VerifyAdditionalFiles(expectIssues, webConfigPath);
        }

        [TestMethod]
        public void DatabasePasswordsShouldBeSecure_CS_ExternalConnection()
        {
            var root = Path.Combine("TestCases", "WebConfig", "DatabasePasswordsShouldBeSecure", "ExternalConfig");
            var webConfigPath = WebConfigPath("ExternalConfig");
            var externalConfigPath = Path.Combine(root, "external.config");
            VerifyAdditionalFiles(false, webConfigPath, externalConfigPath);
        }

        [TestMethod]
        public void DatabasePasswordsShouldBeSecure_CS_CorruptAndNonExistingWebConfigs_ShouldNotFail()
        {
            var corruptFilePath = WebConfigPath("Corrupt");
            var nonExistentFilePath = WebConfigPath("NonExistingDirectory");
            VerifyAdditionalFiles(false, corruptFilePath, nonExistentFilePath);
        }

        [TestMethod]
        [DataRow(true, "Values")]
        [DataRow(false, "UnexpectedContent", "ArrayInside")]
        [DataRow(false, "UnexpectedContent", "EmptyArray")]
        [DataRow(false, "UnexpectedContent", "EmptyFile")]
        [DataRow(false, "UnexpectedContent", "WrongStructure")]
        [DataRow(false, "UnexpectedContent", "ConnectionStringComment")]
        [DataRow(false, "UnexpectedContent", "ValueKind")]
        [DataRow(false, "UnexpectedContent", "PropertyKinds")]
        [DataRow(false, "UnexpectedContent", "Null")]
        public void DatabasePasswordsShouldBeSecure_CS_AppSettings(bool expectIssues, params string[] folders)
        {
            var appSettingsPath = AppSettingsPath(folders);
            VerifyAdditionalFiles(expectIssues, appSettingsPath);
        }

        [TestMethod]
        public void DatabasePasswordsShouldBeSecure_CS_CorruptAndNonExistingAppSettings_ShouldNotFail()
        {
            var corruptFilePath = AppSettingsPath("Corrupt");
            var nonExistentFilePath = AppSettingsPath("NonExistingDirectory");
            VerifyAdditionalFiles(false, corruptFilePath, nonExistentFilePath);
        }

        private static string WebConfigPath(string folder) =>
            Path.Combine("TestCases", "WebConfig", "DatabasePasswordsShouldBeSecure", folder, "Web.config");

        private static string AppSettingsPath(params string[] folders) =>
            Path.Combine(["TestCases", "AppSettings", "DatabasePasswordsShouldBeSecure", .. folders, "appsettings.json"]);

        private void VerifyAdditionalFiles(bool expectIssues, string additionalSourceFile, params string[] additionalFilesToAnalyze)
        {
            var withAdditionalSourceFiles = builder
                .AddSnippet("// Nothing to see here")
                .WithAdditionalFilePath(AnalysisScaffolding.CreateSonarProjectConfigWithFilesToAnalyze(TestContext, additionalFilesToAnalyze.Append(additionalSourceFile).ToArray()))
                .AddAdditionalSourceFiles(additionalSourceFile);
            if (expectIssues)
            {
                withAdditionalSourceFiles.Verify();
            }
            else
            {
                withAdditionalSourceFiles.VerifyNoIssues();
            }
        }

        private static IEnumerable<MetadataReference> GetReferences(string entityFrameworkCoreVersion, string oracleVersion) =>
            Enumerable.Empty<MetadataReference>()
                      .Concat(MetadataReferenceFacade.SystemData)
                      .Concat(MetadataReferenceFacade.SystemComponentModelPrimitives)
                      .Concat(NuGetMetadataReference.MicrosoftEntityFrameworkCore(entityFrameworkCoreVersion))
                      .Concat(NuGetMetadataReference.MicrosoftEntityFrameworkCoreSqliteCore(entityFrameworkCoreVersion))
                      .Concat(NuGetMetadataReference.MicrosoftEntityFrameworkCoreSqlServer(entityFrameworkCoreVersion))
                      .Concat(NuGetMetadataReference.OracleEntityFrameworkCore(oracleVersion))
                      .Concat(NuGetMetadataReference.MySqlDataEntityFrameworkCore())
                      .Concat(NuGetMetadataReference.NpgsqlEntityFrameworkCorePostgreSQL(entityFrameworkCoreVersion));
    }
}

#endif
