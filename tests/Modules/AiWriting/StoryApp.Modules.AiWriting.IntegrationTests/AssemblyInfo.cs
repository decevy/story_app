using StoryApp.Modules.AiWriting.IntegrationTests;
using Xunit;

// One host and database for the whole project. Tests don't clean up, so each test makes its own stories.
[assembly: AssemblyFixture(typeof(AiWritingHostFactory))]
