@echo off
rem Builds BearCursor.exe, DogCursor.exe, KidCursor.exe, SharkCursor.exe and BunnyCursor.exe with the C# compiler that ships with Windows.
cd /d "%~dp0"
set CSC="%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /optimize+ /platform:x64 /target:winexe
set RES=/resource:src\rabbit.frag,rabbit.frag /resource:src\bear.frag,bear.frag /resource:src\dog.frag,dog.frag /resource:src\kid.frag,kid.frag /resource:src\shark.frag,shark.frag /resource:src\bunny.frag,bunny.frag
set RES=%RES% /resource:src\loading-bear.png,loading-bear.png /resource:src\loading-bear.txt,loading-bear.txt /resource:src\loading-dog.png,loading-dog.png /resource:src\loading-dog.txt,loading-dog.txt
set RES=%RES% /resource:src\loading-kid.png,loading-kid.png /resource:src\loading-kid.txt,loading-kid.txt
set RES=%RES% /resource:src\loading-shark.png,loading-shark.png /resource:src\loading-shark.txt,loading-shark.txt
set RES=%RES% /resource:src\loading-bunny.png,loading-bunny.png /resource:src\loading-bunny.txt,loading-bunny.txt
set REF=/r:System.Windows.Forms.dll,System.Drawing.dll src\*.cs
%CSC% /out:BearCursor.exe %RES% %REF% || exit /b 1
%CSC% /define:DOG /out:DogCursor.exe %RES% %REF% || exit /b 1
%CSC% /define:KID /out:KidCursor.exe %RES% %REF% || exit /b 1
%CSC% /define:SHARK /out:SharkCursor.exe %RES% %REF% || exit /b 1
%CSC% /define:BUNNY /out:BunnyCursor.exe %RES% %REF%
