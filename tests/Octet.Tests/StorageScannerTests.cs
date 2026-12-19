using Xunit;

namespace Octet.Tests;

public sealed class StorageScannerTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("octet-tests-").FullName;

    public void Dispose() => Directory.Delete(root, recursive: true);

    private void File(string relative, int size)
    {
        var path = Path.Join(root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllBytes(path, new byte[size]);
    }

    private ScanResult Scan() => StorageScanner.Scan(root, null, CancellationToken.None);

    [Fact]
    public void Sizes_and_counts_add_up_through_the_tree()
    {
        File("a.bin", 300);
        File("docs/b.txt", 1000);
        File("docs/deep/c.txt", 50);
        Directory.CreateDirectory(Path.Join(root, "empty"));

        var result = Scan();

        Assert.Equal(1350, result.Root.Size);
        Assert.Equal(3, result.Root.Files);
        Assert.Equal(3, result.Root.Folders);
        Assert.Equal(0, result.Unreadable);
        var docs = result.Root.Children!.Single(item => item.Name == "docs");
        Assert.Equal(1050, docs.Size);
        Assert.Equal(2, docs.Files);
        Assert.Equal(1, docs.Folders);
        Assert.Equal(Path.Join(root, "docs", "deep", "c.txt"), docs.Children!.Single(i => i.Name == "deep").Children![0].FullPath);
    }

    [Fact]
    public void Children_are_sorted_largest_first_then_by_name()
    {
        File("small.bin", 10);
        File("B.bin", 500);
        File("a.bin", 500);
        File("big/x.bin", 2000);

        var names = Scan().Root.Children!.Select(item => item.Name);

        Assert.Equal(["big", "a.bin", "B.bin", "small.bin"], names);
    }

    [Fact]
    public void Symbolic_links_are_skipped_not_followed()
    {
        File("real/data.bin", 400);
        Directory.CreateSymbolicLink(Path.Join(root, "link"), Path.Join(root, "real"));

        var result = Scan();

        Assert.Equal(400, result.Root.Size);
        Assert.Equal(1, result.ReparsePoints);
        Assert.DoesNotContain(result.Root.Children!, item => item.Name == "link");
    }

    [Fact]
    public void The_root_keeps_its_full_path_and_shows_its_folder_name()
    {
        var result = StorageScanner.Scan(root + Path.DirectorySeparatorChar, null, CancellationToken.None);

        Assert.Equal(root, result.Root.FullPath);
        Assert.Equal(Path.GetFileName(root), result.Root.DisplayName);
        Assert.Equal("Dossier", result.Root.Kind);
    }

    [Fact]
    public void A_cancelled_scan_throws()
    {
        File("a.bin", 1);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => StorageScanner.Scan(root, null, cancelled.Token));
    }

    [Fact]
    public void Ranking_without_query_keeps_the_largest_files_only()
    {
        File("one.bin", 100);
        File("two.bin", 300);
        File("sub/three.bin", 200);
        File("sub/four.bin", 50);

        var ranked = StorageScanner.Rank(Scan().Root, "", 2, CancellationToken.None);

        Assert.Equal(4, ranked.Total);
        Assert.Equal(["two.bin", "three.bin"], ranked.Items.Select(item => item.Name));
    }

    [Fact]
    public void Search_ignores_case_and_accents_and_also_finds_folders()
    {
        File("Résumé.pdf", 10);
        File("resumes/cv.pdf", 20);
        File("autre.txt", 30);

        var ranked = StorageScanner.Rank(Scan().Root, "RESUME", 10, CancellationToken.None);

        Assert.Equal(2, ranked.Total);
        Assert.Equal(["resumes", "Résumé.pdf"], ranked.Items.Select(item => item.Name));
    }
}
