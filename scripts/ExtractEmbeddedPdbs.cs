// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

// Extracts the embedded portable PDB of each given assembly into a standalone .pdb next to it, so the official symbol archive
// (which only picks up .pdb files) can index it. The modern projects use DebugType=embedded and run this after continuous
// integration builds, from scripts\Microsoft.Xaml.Behaviors.Symbols.targets.
//
// Run with: dotnet run ExtractEmbeddedPdbs.cs -- <assembly>... (from a folder without a project file)
#:property AllowUnsafeBlocks=true

using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

if (args.Length == 0)
{
    Console.Error.WriteLine("No assemblies given.");
    return 1;
}

foreach (string assembly in args)
{
    using PEReader peReader = new(File.OpenRead(assembly));

    DebugDirectoryEntry codeView = peReader.ReadDebugDirectory().Single(static entry => entry.Type == DebugDirectoryEntryType.CodeView);
    DebugDirectoryEntry embedded = peReader.ReadDebugDirectory().Single(static entry => entry.Type == DebugDirectoryEntryType.EmbeddedPortablePdb);

    // The CodeView entry has the PDB file name that the debugger and symbol servers look for
    string pdbName = Path.GetFileName(peReader.ReadCodeViewDebugDirectoryData(codeView).Path);
    string pdbPath = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(assembly))!, pdbName);

    // The reader exposes the decompressed portable PDB, which is exactly what a standalone .pdb file contains
    using MetadataReaderProvider provider = peReader.ReadEmbeddedPortablePdbDebugDirectoryData(embedded);

    unsafe
    {
        MetadataReader reader = provider.GetMetadataReader();

        File.WriteAllBytes(pdbPath, new ReadOnlySpan<byte>(reader.MetadataPointer, reader.MetadataLength));
    }

    Console.WriteLine($"Extracted {pdbPath}.");
}

return 0;