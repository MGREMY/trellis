using MGremy.Platform.Modules;

namespace MGremy.Platform.Tests.Modules;

public sealed partial class ModuleNamesTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Theory]
        [InlineData("blogs", "Modules:Blogs")]
        [InlineData("blog-posts", "Modules:BlogPosts")]
        [InlineData("a-b-c", "Modules:ABC")]
        public void ConfigurationSection_ModuleId_IsPascalCaseBelowModules(string id, string expected)
        {
            ModuleNames.ConfigurationSection(id).ShouldBe(expected);
        }

        [Fact]
        public void Message_TypeOfAModule_IsPrefixedByTheModuleInKebabCase()
        {
            ModuleNames.Message("blogs", typeof(BlogArchived)).ShouldBe("blogs.blog-archived");
        }

        [Fact]
        public void Queue_MessageOfAnotherModule_NamesTheSubscriberThenThePublisher()
        {
            ModuleNames.Queue("posts", "blogs", typeof(BlogArchived)).ShouldBe("posts.on.blogs.blog-archived");
        }

        [Fact]
        public void Job_CommandType_IsPrefixedByTheModuleInKebabCase()
        {
            ModuleNames.Job("blogs", typeof(PurgeDrafts)).ShouldBe("blogs.purge-drafts");
        }

        [Theory]
        [InlineData("blogs", "blogs")]
        [InlineData("blog-posts", "blog_posts")]
        public void Schema_ModuleId_ReplacesTheDashes(string id, string expected)
        {
            ModuleNames.Schema(id).ShouldBe(expected);
        }

        private sealed record BlogArchived;

        private sealed record PurgeDrafts;
    }
}
