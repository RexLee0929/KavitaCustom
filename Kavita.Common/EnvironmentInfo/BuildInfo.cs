using System;
using System.Reflection;

namespace Kavita.Common.EnvironmentInfo;

public static class BuildInfo
{
    public static readonly Version Version = Assembly.GetExecutingAssembly().GetName().Version;
    public static string AppName { get; } = "Kavita";

    /// <summary>
    /// Manga Custom fork (Kavita Custom): upstream base version this fork is built on.
    /// Update this ONLY when rebasing onto a new upstream release.
    /// Keep in sync with <see cref="Version"/> (AssemblyVersion in Kavita.Common.csproj),
    /// which intentionally tracks the upstream version — see the note there.
    /// </summary>
    public const string UpstreamVersion = "0.9.1.4";

    /// <summary>
    /// Manga Custom fork (Kavita Custom): fork version, shown to users everywhere.
    /// Versioning rules:
    ///   - 3rd digit bumps when rebasing onto a new upstream release (1.0.1.0, 1.0.2.0, ...);
    ///   - 4th digit bumps for fork-only changes (1.0.0.1, 1.0.0.2, ...);
    ///   - 1st/2nd digits are reserved for maintainer-decided major milestones.
    /// </summary>
    public const string ForkVersion = "1.0.0.0";

    /// <summary>
    /// Manga Custom fork: full display version, e.g. "Kavita Custom v1.0.0.0 (上游 0.9.1.4)".
    /// Shown on the settings/system page via ServerInfoSlimDto.KavitaVersion.
    /// </summary>
    public static string DisplayVersion => $"Kavita Custom v{ForkVersion} (上游 {UpstreamVersion})";
}
