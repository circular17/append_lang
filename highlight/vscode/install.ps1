# Makes the package of the extension and installs it in VS Code. Additional arguments are given to VS Code.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem

$manifest = Get-Content (Join-Path $PSScriptRoot 'package.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$package = Join-Path ([IO.Path]::GetTempPath()) "$($manifest.name)-$($manifest.version).vsix"
if (Test-Path $package) { Remove-Item $package }

$archive = [IO.Compression.ZipFile]::Open($package, 'Create')
function Add-Text($name, $text) {
    $writer = New-Object IO.StreamWriter($archive.CreateEntry($name).Open())
    $writer.Write($text)
    $writer.Dispose()
}
try {
    Add-Text '[Content_Types].xml' @'
<?xml version="1.0" encoding="utf-8"?>
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension=".json" ContentType="application/json"/><Default Extension=".md" ContentType="text/markdown"/><Default Extension=".vsixmanifest" ContentType="text/xml"/></Types>
'@
    Add-Text 'extension.vsixmanifest' @"
<?xml version="1.0" encoding="utf-8"?>
<PackageManifest Version="2.0.0" xmlns="http://schemas.microsoft.com/developer/vsx-schema/2011">
  <Metadata>
    <Identity Language="en-US" Id="$($manifest.name)" Version="$($manifest.version)" Publisher="$($manifest.publisher)"/>
    <DisplayName>$($manifest.displayName)</DisplayName>
    <Description xml:space="preserve">$($manifest.description)</Description>
    <Properties><Property Id="Microsoft.VisualStudio.Code.Engine" Value="$($manifest.engines.vscode)"/></Properties>
  </Metadata>
  <Installation><InstallationTarget Id="Microsoft.VisualStudio.Code"/></Installation>
  <Dependencies/>
  <Assets><Asset Type="Microsoft.VisualStudio.Code.Manifest" Path="extension/package.json" Addressable="true"/></Assets>
</PackageManifest>
"@
    foreach ($file in 'package.json', 'README.md', 'CHANGELOG.md', 'language-configuration.json', 'syntaxes/append.tmLanguage.json') {
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, (Join-Path $PSScriptRoot $file), "extension/$file")
    }
}
finally { $archive.Dispose() }

$command = Get-Command code -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
$code = if ($command) { $command.Source } else {
    "$env:LOCALAPPDATA\Programs\Microsoft VS Code\bin\code.cmd", "$env:ProgramFiles\Microsoft VS Code\bin\code.cmd" |
        Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $code) { throw "VS Code was not found. In VS Code, choose 'Install from VSIX...' in the extensions view: $package" }
& $code --install-extension $package --force @args
exit $LASTEXITCODE
