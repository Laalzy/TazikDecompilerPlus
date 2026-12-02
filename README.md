# TazikDecompiler+

**Pretty useless, but at the same time maybe useful** if you want to get `.cs` files from C# compiled `.dll` files.  
(Expect obfuscated ones to give you messy code — same classes, but spaghetti inside.)

> No magic here. Just [ICSharpCode.Decompiler](https://github.com/icsharpcode/ILSpy) doing the job — I just made it easier for a normal user.

## Usage

- Select a `.dll` file
- Pick an output folder (or leave it default — it creates a `decompiled` folder next to the DLL)
- *(Optional)* Check **Enable logging** to save `tazik_decompiler_log.txt` next to the DLL
- Press **Reverse** and wait for your `.cs` files

## Notes

- Obfuscated DLLs still give you spaghetti code, **but** cursed type/namespace names with invalid Windows characters now get safely sanitized (with a short hash so nothing overwrites itself) instead of crashing
- Nested types stay inside their parent `.cs` file — no more duplicate file errors
- Outputs UTF-8 `.cs` files with modern C# syntax support (`LanguageVersion.Latest`) and strips raw `//IL_` comments
- Dark theme included, because light mode is pain
- Still a hobby/test build, so expect weird behaviour on heavily mangled assemblies

## Open Source

This project is **open source**. You're free to fork it, change it, improve it, or break it.  
Pull requests are welcome if you actually make something better!

## Security

**This is important.**

- **Always build from the official source code.**
- **Never trust pre-compiled binaries from forks or random sites — they may contain malware.**
- **The safest way is to clone this repo and build it yourself in Visual Studio.**
- **That way you know exactly what you're running.**

Don't be that person who grabs a random version of TazikDecompiler from an unofficial GitHub repo or sketchy site and wonders why their PC is mining crypto. Build it yourself.
