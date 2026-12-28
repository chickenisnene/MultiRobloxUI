# Uses the C# compiler that ships with Windows, so nothing has to be installed.
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /codepage:65001 "/out:$PSScriptRoot\MultiRobloxUI.exe" "$PSScriptRoot\MultiRobloxUI.cs"
exit $LASTEXITCODE
