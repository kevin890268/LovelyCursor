@echo off
rem Builds BunnyCursor.exe with the C# compiler that ships with Windows.
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /optimize+ /platform:x64 /target:winexe /out:BunnyCursor.exe /resource:src\rabbit.frag,rabbit.frag /resource:src\bear.frag,bear.frag /resource:src\loading.png,loading.png /resource:src\loading.txt,loading.txt /r:System.Windows.Forms.dll,System.Drawing.dll src\*.cs
