namespace App.E2ETests;

[Collection(E2ECollection.Name)]
public class FromDiskTests
{
    private readonly E2EFixture _fixture;

    public FromDiskTests(E2EFixture fixture) => _fixture = fixture;

    // AC-13: the session fails on any request that is not a file:// URL of the repository.
    [Fact]
    public async Task AC12_file_url_shows_sample_result()
    {
        await using var session = await PageSession.StartAsync(_fixture);
        await session.RunAsync(async page =>
        {
            await session.GotoFileUrlAsync();
            await session.ChooseFileAsync(TestFiles.Sample);
            await ResultExpect.SampleAsync(page);
        });
    }
}
