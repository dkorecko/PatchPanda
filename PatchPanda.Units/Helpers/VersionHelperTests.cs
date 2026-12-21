namespace PatchPanda.Units.Helpers;

public class VersionHelperTests
{
    [Fact]
    public void IsSameVersionAs_IgnoresVPrefix()
    {
        Assert.True("v1.2.3".IsSameVersionAs("1.2.3"));
    }

    [Fact]
    public void IsSameVersionAs_DetectsDifferentVersions()
    {
        Assert.False("v1.2.3".IsSameVersionAs("v1.2.4"));
    }

    [Fact]
    public void IsNewerThan_DetectsNewerVersion()
    {
        Assert.True("v1.2.4".IsNewerThan("v1.2.3"));
        Assert.False("v1.2.3".IsNewerThan("v1.2.3"));
    }

    [Fact]
    public void IsNewerThan_HandlesAtStyleVersions()
    {
        Assert.True("n8n@1.119.2".IsNewerThan("1.118.1"));
    }

    [Fact]
    public void NewerComparison_OrdersCorrectly()
    {
        var result = VersionHelper.NewerComparison("v1.2.4", "v1.2.3");
        Assert.Equal(-1, result);
    }

    [Fact]
    public void BuildRegexFromVersion_MatchesExpectedPattern()
    {
        var regex = VersionHelper.BuildRegexFromVersion("v1.2.3");

        var re = new Regex(regex);

        Assert.Matches(re, "v1.2.3");
        Assert.DoesNotMatch(re, "v1.2.3-alpha");
    }

    [Fact]
    public void IsNewerThan_HandlesLsSuffix()
    {
        Assert.True("v1.5.3-ls325".IsNewerThan("v1.5.3-ls324"));
        Assert.False("v1.5.3-ls324".IsNewerThan("v1.5.3-ls325"));
    }

    [Fact]
    public void BuildRegexFromVersion_HandlesLsAndRsuffix()
    {
        var regex1 = VersionHelper.BuildRegexFromVersion("v1.5.3-ls325");
        var re1 = new Regex(regex1);
        Assert.Matches(re1, "v1.5.3-ls325");

        var regex2 = VersionHelper.BuildRegexFromVersion("v1.2.3-r123");
        var re2 = new Regex(regex2);
        Assert.Matches(re2, "v1.2.3-r123");
    }

    [Fact]
    public void IsSameVersionAs_IgnoresExtraNumericSegments()
    {
        Assert.True("v1.2.3.0".IsSameVersionAs("1.2.3.0"));
        Assert.False("v1.2.3.1".IsSameVersionAs("1.2.3.0"));
    }

    [Fact]
    public void IsNewerThan_HandlesMoreThanThreeSegments()
    {
        Assert.True("v1.2.3.4".IsNewerThan("v1.2.3.3"));
        Assert.False("v1.2.3.4".IsNewerThan("v1.2.4.0"));
    }

    private static readonly TimeSpan PublishedBeforeTolerance = TimeSpan.FromHours(24);

    private static (string? TagName, DateTimeOffset PublishedAt) ReleasePublished(
        string tagName,
        string publishedAt
    ) => (tagName, DateTimeOffset.Parse(publishedAt));

    [Fact]
    public void GetTagsPublishedBeforeCurrentVersion_FindsTagsFromOlderVersioningScheme()
    {
        var releases = new[]
        {
            ReleasePublished("v1.0.8", "2026-12-20T08:00:00Z"),
            ReleasePublished("v1.0.7", "2026-12-18T08:00:00Z"),
            ReleasePublished("v1.0.0", "2026-12-08T08:00:00Z"),
            ReleasePublished("v2026.9.24", "2026-09-24T08:00:00Z"),
            ReleasePublished("v2026.9.21", "2026-09-21T08:00:00Z"),
        };

        var olderTags = VersionHelper.GetTagsPublishedBeforeCurrentVersion(
            releases,
            "v1.0.7",
            PublishedBeforeTolerance,
            TestData.REGEX
        );

        Assert.Contains("v2026.9.24", olderTags);
        Assert.Contains("v2026.9.21", olderTags);
        Assert.DoesNotContain("v1.0.8", olderTags);
        Assert.DoesNotContain("v1.0.7", olderTags);
    }

    [Fact]
    public void GetTagsPublishedBeforeCurrentVersion_ReturnsEmpty_WhenCurrentReleaseIsMissing()
    {
        var releases = new[]
        {
            ReleasePublished("v1.0.8", "2026-12-20T08:00:00Z"),
            ReleasePublished("v2026.9.24", "2026-09-24T08:00:00Z"),
        };

        var olderTags = VersionHelper.GetTagsPublishedBeforeCurrentVersion(
            releases,
            "v1.0.7",
            PublishedBeforeTolerance,
            TestData.REGEX
        );

        Assert.Empty(olderTags);
    }

    [Fact]
    public void GetTagsPublishedBeforeCurrentVersion_KeepsReleasesPublishedWithinTolerance()
    {
        var releases = new[]
        {
            ReleasePublished("v2.0.0", "2026-12-18T06:00:00Z"),
            ReleasePublished("v1.9.5", "2026-12-18T08:00:00Z"),
        };

        var olderTags = VersionHelper.GetTagsPublishedBeforeCurrentVersion(
            releases,
            "v1.9.5",
            PublishedBeforeTolerance,
            TestData.REGEX
        );

        Assert.Empty(olderTags);
    }

    [Fact]
    public void GetTagsPublishedBeforeCurrentVersion_MatchesCurrentReleaseWithoutVPrefix()
    {
        var releases = new[]
        {
            ReleasePublished("v1.0.7", "2026-12-18T08:00:00Z"),
            ReleasePublished("v2026.9.24", "2026-09-24T08:00:00Z"),
        };

        var olderTags = VersionHelper.GetTagsPublishedBeforeCurrentVersion(
            releases,
            "1.0.7",
            PublishedBeforeTolerance,
            VersionHelper.BuildRegexFromVersion("1.0.7")
        );

        Assert.Equal(["v2026.9.24"], olderTags);
    }

    [Fact]
    public void GetTagsPublishedBeforeCurrentVersion_UsesEarliestReleaseOfCurrentVersion()
    {
        var releases = new[]
        {
            ReleasePublished("1.0.7", "2026-12-18T08:00:00Z"),
            ReleasePublished("v1.0.7", "2026-11-01T08:00:00Z"),
            ReleasePublished("v2026.10.30", "2026-10-30T08:00:00Z"),
            ReleasePublished("v2026.11.15", "2026-11-15T08:00:00Z"),
        };

        var olderTags = VersionHelper.GetTagsPublishedBeforeCurrentVersion(
            releases,
            "v1.0.7",
            PublishedBeforeTolerance,
            TestData.REGEX
        );

        Assert.Equal(["v2026.10.30"], olderTags);
    }

    [Fact]
    public void IsSameVersionAs_HandlesNumbersBeyondInt32()
    {
        Assert.False("backup-20261218080000.1.0".IsSameVersionAs("v1.0.7"));
        Assert.True("v20261218080000.1.0".IsSameVersionAs("20261218080000.1.0"));
        Assert.True("v1.02.0".IsSameVersionAs("v1.2.0"));
    }

    [Fact]
    public void GetTagsPublishedBeforeCurrentVersion_IgnoresUnrelatedTagsWithLargeNumbers()
    {
        var releases = new[]
        {
            ReleasePublished("v1.0.7", "2026-12-18T08:00:00Z"),
            ReleasePublished("backup-20261218080000.1.0", "2026-12-18T09:00:00Z"),
            ReleasePublished("v2026.9.24", "2026-09-24T08:00:00Z"),
        };

        var olderTags = VersionHelper.GetTagsPublishedBeforeCurrentVersion(
            releases,
            "v1.0.7",
            PublishedBeforeTolerance,
            TestData.REGEX
        );

        Assert.Equal(["v2026.9.24"], olderTags);
    }
}
