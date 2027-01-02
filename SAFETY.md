# Is this mod safe?

You are right to ask. Software Inc. runs code mods with the same rights as the game itself, so only switch on the ones you trust. This page says what Supply Chain Contracts does and how to check it.

## What runs on your computer

Only the `.cs` files in [code-mod/Supply Chain Contracts](code-mod/Supply%20Chain%20Contracts). That folder is the whole mod, and it is what the Workshop gives you.

The rest of this repository is not part of the mod. The folders `research` and `tools` hold the scripts I used to build and test it. Those do start programs and touch files: they copy the game to a private folder, start that copy without a window, play test matches and delete the test saves afterwards. The mod never starts them, they are not on the Workshop, and you do not need them to play. Everything below is about the mod itself.

## What it does

- It changes the running game: the market, companies, products and a few windows.
- It stores its own data inside your saved game, as text.
- It reads its settings through the game, from `3866963830Setting.txt` in the `DLLMods` folder (`Supply Chain ContractsSetting.txt` if you installed it by hand).
- It writes lines that start with "Supply Chain Contracts:" to the game's log.

## What the code does not contain

- Network access. It sends nothing and downloads nothing.
- Reading or writing files itself. Saves and settings go through the game's own functions.
- Starting other programs, or calling Windows directly.
- Reflection or other tricks to reach what the game closes to mods.
- DLL files, hidden text or web addresses.

## Check it yourself

The mod is made of `.cs` files, which you can open in any text editor. The game compiles them on your computer.

1. In your own copy of the mod, look at the `.cs` files. They should be the same as in [code-mod/Supply Chain Contracts](code-mod/Supply%20Chain%20Contracts). The game adds a `.dcache` and a `.bin` file when it compiles them.
2. Search those files for code that could reach outside the game. In PowerShell, inside the folder of the mod:

   ```powershell
   Select-String -Path *.cs -Pattern 'System\.(IO|Net|Diagnostics|Reflection|Runtime|Threading)|DllImport|unsafe|Process\.|WebClient|UnityWebRequest|OpenURL|Assembly\.|Activator|https?://'
   ```

   It should find nothing.
3. Look at the `using` lines at the top of the files. They only name collections, text, number formats, Unity and Tyd, the game's own data format.

A search like this is a good first check, not proof. If you know C#, please read the code as well.

## What can still go wrong

The mod can have bugs, and it changes the economy of your game. Keep a copy of a save before you use the mod with it.

Found something that looks wrong? [Open an issue](https://github.com/TommasoRibaudo/software-inc-supply-chain/issues).
