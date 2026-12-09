using StoryApp.Testing;
using Xunit;

// One host and database for the whole project. Tests don't clean up, so each test uses its own data (see Unique).
[assembly: AssemblyFixture(typeof(HostFactory))]
