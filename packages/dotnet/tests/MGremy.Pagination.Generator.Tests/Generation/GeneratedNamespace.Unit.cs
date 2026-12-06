using MGremy.Pagination.Generator.Tests.TestInfrastructure;

namespace MGremy.Pagination.Generator.Tests.Generation;

/// <summary>The public extensions are generated in the namespace of each class annotated for the entity.</summary>
public sealed partial class GeneratedNamespaceTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private const string Entity =
            """
            namespace Models
            {
                public class User
                {
                    public System.Guid Id { get; set; }
                }
            }
            """;

        [Fact]
        public void Generator_HandlerInAnotherNamespace_GeneratesExtensionsInTheHandlerNamespace()
        {
            var result = GeneratorRunner.Run(Entity +
                """
                namespace App.Users
                {
                    [MGremy.Pagination.PaginationHandlerFor<Models.User>]
                    public sealed class UserGet;
                }
                """);

            result.CompilationErrors.ShouldBeEmpty();
            result.Output.GetTypeByMetadataName("App.Users.UserPaginationExtensions").ShouldNotBeNull();
            result.Output.GetTypeByMetadataName("Models.UserPaginationExtensions").ShouldBeNull();
        }

        [Fact]
        public void Generator_EntityHandledInTwoNamespaces_GeneratesExtensionsInEach()
        {
            var result = GeneratorRunner.Run(Entity +
                """
                namespace App.Users
                {
                    [MGremy.Pagination.PaginationHandlerFor<Models.User>]
                    public sealed class UserGet;
                }

                namespace App.Exports
                {
                    [MGremy.Pagination.PaginationHandlerFor<Models.User>]
                    public sealed class UserExport;
                }
                """);

            result.Diagnostics.ShouldBeEmpty();
            result.CompilationErrors.ShouldBeEmpty();
            result.Output.GetTypeByMetadataName("App.Users.UserPaginationExtensions").ShouldNotBeNull();
            result.Output.GetTypeByMetadataName("App.Exports.UserPaginationExtensions").ShouldNotBeNull();
        }

        [Fact]
        public void Generator_HandlerInGlobalNamespace_GeneratesExtensionsInGlobalNamespace()
        {
            var result = GeneratorRunner.Run(Entity +
                """

                [MGremy.Pagination.PaginationHandlerFor<Models.User>]
                public sealed class UserGet;
                """);

            result.CompilationErrors.ShouldBeEmpty();
            result.Output.GetTypeByMetadataName("UserPaginationExtensions").ShouldNotBeNull();
        }
    }
}
