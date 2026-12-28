#requires -Version 7.2
using namespace System.Security.Cryptography
param([Parameter(Mandatory)][string]$Zip)
$ErrorActionPreference='Stop'
$path=(Resolve-Path -LiteralPath $Zip).ProviderPath
if ([IO.Path]::GetFileName($path) -cnotmatch '^GobbyLab\.Plugin\.Updater-([0-9]+\.[0-9]+\.[0-9]+)\.zip$'){throw 'Invalid application archive name'}
$version=$Matches[1]
$bytes=[IO.File]::ReadAllBytes($path)
if($bytes.Length -gt 4194304){throw 'ZIP exceeds self-update size limit'}
$archive=[IO.Compression.ZipArchive]::new([IO.MemoryStream]::new($bytes))
try {
    $entries=@($archive.Entries | Where-Object FullName -Like '*.exe')
    if($entries.Count -ne 1 -or $entries[0].FullName -cne 'GobbyLab.Plugin.Updater.exe' -or $entries[0].Length -gt 4194304){throw 'Unexpected application ZIP'}
    $file=Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString()+'.exe')
    [IO.Compression.ZipFileExtensions]::ExtractToFile($entries[0],$file)
    try{
        $id=[Reflection.AssemblyName]::GetAssemblyName($file)
        if($id.Name -cne 'GobbyLab.Plugin.Updater' -or $id.Version.ToString() -cne "$version.0"){throw 'Wrong EXE or version'}
    }finally{Remove-Item -LiteralPath $file}
}finally{$archive.Dispose()}
$key=[CngKey]::Open('GobbyLab.PluginUpdater.Release.v1')
try {
    $rsa=[RSACng]::new($key)
    try {
        $pub=$rsa.ExportParameters($false)
        if([Convert]::ToHexString([SHA256]::HashData($pub.Modulus)) -ine '765b2555b842e80be4f56f98b7d8cd2a6c5b3f19fb813a7e1bbb02a0559a1d9a' -or [Convert]::ToBase64String($pub.Exponent) -cne 'AQAB'){throw 'Public key mismatch. Do not generate another key.'}
        $sig=$rsa.SignData($bytes,[HashAlgorithmName]::SHA256,[RSASignaturePadding]::Pkcs1)
        if(!$rsa.VerifyData($bytes,$sig,[HashAlgorithmName]::SHA256,[RSASignaturePadding]::Pkcs1)){throw 'Invalid signature'}
        [IO.File]::WriteAllBytes("$path.sig",$sig)
        Write-Host "Signature verified for $version"
    }finally{$rsa.Dispose()}
}finally{$key.Dispose()}
