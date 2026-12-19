@echo off
cd /d "%~dp0"
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /platform:x64 /out:bal.exe /r:System.Web.Extensions.dll /r:netstandard.dll /r:Nefarius.ViGEm.Client.dll Bal.cs State.cs Commands.cs Tests.cs Live.cs Background.cs PadHost.cs Agent.cs Navigator.cs
