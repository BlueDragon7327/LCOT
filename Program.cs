using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Linq;
using System.Threading;

class Program
{
    static readonly string userFolder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    static readonly string accountsFilePath = Path.Combine(userFolder, ".lunarclient", "settings", "game", "accounts.json");
    static JsonObject accountsJson = new JsonObject();

    static void Main()
    {
        SplashScreen();

        LoadAccounts();

        bool running = true;
        while (running)
        {
            Console.Clear();
            ShowHeader();

            PrintMenu();
            string choice = Console.ReadLine()?.Trim();

            switch (choice)
            {
                case "1":
                    CreateAccountPrompt();
                    break;
                case "2":
                    RemoveAccountsMenu();
                    break;
                case "3":
                    ViewAccounts();
                    break;
                case "4":
                    WriteColor("Thanks for using LCOT! Peace out 👋", ConsoleColor.Magenta);
                    running = false;
                    break;
                default:
                    WriteColor("🤨 huh? Pick a valid option (1-4)!", ConsoleColor.Red);
                    Pause();
                    break;
            }
        }
    }

    static void SplashScreen()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(@"
    __    __________  ______
   / /   / ____/ __ \/_  __/
  / /   / /   / / / / / /   
 / /___/ /___/ /_/ / / /    
/_____/\____/\____/ /_/     
");
        Console.ResetColor();
        WriteColor("🔥 Welcome to LCOT - Lunar Client Offline Tool 🔥", ConsoleColor.Yellow);
        WriteColor("Loading", ConsoleColor.Green);
        for (int i = 0; i < 3; i++)
        {
            Thread.Sleep(600);
            Console.Write(".");
        }
        Console.WriteLine("\n");
        Thread.Sleep(600);
    }

    static void ShowHeader()
    {
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.WriteLine("==============================================");
        Console.WriteLine("          Lunar Client Offline Tool");
        Console.WriteLine("==============================================\n");
        Console.ResetColor();
    }

    static void PrintMenu()
    {
        WriteColor("What’s good? What do you wanna do?", ConsoleColor.Cyan);
        WriteColor("1. Create a new cracked account", ConsoleColor.Green);
        WriteColor("2. Remove accounts", ConsoleColor.Green);
        WriteColor("3. View installed accounts", ConsoleColor.Green);
        WriteColor("4. Exit the tool", ConsoleColor.Green);
        Console.Write("Your choice (1-4): ");
    }

    static void LoadAccounts()
    {
        try
        {
            if (File.Exists(accountsFilePath))
            {
                string jsonText = File.ReadAllText(accountsFilePath);
                var parsed = JsonNode.Parse(jsonText);
                if (parsed is JsonObject root)
                {
                    accountsJson = root;
                }
                else
                {
                    accountsJson = new JsonObject { ["accounts"] = new JsonObject() };
                }
            }
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(accountsFilePath)!);
                accountsJson = new JsonObject { ["accounts"] = new JsonObject() };
                SaveAccounts();
            }
        }
        catch (Exception ex)
        {
            WriteColor($"No bueno — failed to load accounts file: {ex.Message}", ConsoleColor.Red);
            Environment.Exit(1);
        }
    }

    static void SaveAccounts()
    {
        try
        {
            File.WriteAllText(accountsFilePath, accountsJson.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            WriteColor($"Oops! Couldn't save accounts: {ex.Message}", ConsoleColor.Red);
        }
    }

    static void CreateAccountPrompt()
    {
        Console.Write("Enter a username to flex with: ");
        string? username = Console.ReadLine()?.Trim();
        if (!IsValidMinecraftUsername(username))
        {
            WriteColor("⚠️ That username’s sus — might cause server issues.", ConsoleColor.Yellow);
        }

        string? uuid;
        while (true)
        {
            Console.Write("Drop a valid UUID (xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx): ");
            uuid = Console.ReadLine()?.Trim();
            if (IsValidUUID(uuid))
                break;

            WriteColor("Nah, that UUID ain’t it.", ConsoleColor.Yellow);
            Console.Write("Wanna try again? (y/n): ");
            string? retry = Console.ReadLine()?.Trim().ToLower();
            if (retry != "y") return;
        }

        CreateAccount(username!, uuid!);
        SaveAccounts();
        WriteColor($"🎉 Boom! Account '{username}' created.", ConsoleColor.Green);
        Pause();
    }

    static void CreateAccount(string username, string uuid)
    {
        var accounts = accountsJson["accounts"]?.AsObject() ?? new JsonObject();

        var newAcc = new JsonObject
        {
            ["accessToken"] = uuid,
            ["accessTokenExpiresAt"] = "2050-07-02T10:56:30.717167800Z",
            ["eligibleForMigration"] = false,
            ["hasMultipleProfiles"] = false,
            ["legacy"] = true,
            ["persistent"] = true,
            ["userProperties"] = new JsonArray(),
            ["localId"] = uuid,
            ["minecraftProfile"] = new JsonObject
            {
                ["id"] = uuid,
                ["name"] = username
            },
            ["remoteId"] = uuid,
            ["type"] = "Xbox",
            ["username"] = username
        };

        accounts[uuid] = newAcc;
        accountsJson["accounts"] = accounts;
    }

    static void RemoveAccountsMenu()
    {
        Console.Clear();
        WriteColor("What kinda purge you want?", ConsoleColor.Cyan);
        WriteColor("1. Wipe ALL accounts (risky!)", ConsoleColor.Red);
        WriteColor("2. Remove cracked accounts only", ConsoleColor.Yellow);
        WriteColor("3. Remove premium accounts only", ConsoleColor.Yellow);
        Console.Write("Pick your poison (1-3): ");

        string? input = Console.ReadLine()?.Trim();
        var accounts = accountsJson["accounts"]?.AsObject();

        if (accounts == null || accounts.Count == 0)
        {
            WriteColor("No accounts here to delete.", ConsoleColor.Yellow);
            Pause();
            return;
        }

        switch (input)
        {
            case "1":
                accounts.Clear();
                WriteColor("💥 All accounts wiped clean.", ConsoleColor.Red);
                break;
            case "2":
                foreach (var key in accounts.Select(kvp => kvp.Key).ToList())
                {
                    var acc = accounts[key]?.AsObject();
                    string token = acc?["accessToken"]?.ToString() ?? "";
                    if (!IsValidUUID(token))
                        accounts.Remove(key);
                }
                WriteColor("✅ Cracked accounts vanished.", ConsoleColor.Green);
                break;
            case "3":
                foreach (var key in accounts.Select(kvp => kvp.Key).ToList())
                {
                    var acc = accounts[key]?.AsObject();
                    string token = acc?["accessToken"]?.ToString() ?? "";
                    if (IsValidUUID(token))
                        accounts.Remove(key);
                }
                WriteColor("✅ Premium accounts removed.", ConsoleColor.Green);
                break;
            default:
                WriteColor("Bruh, pick 1, 2, or 3 only.", ConsoleColor.Red);
                break;
        }
        SaveAccounts();
        Pause();
    }

    static void ViewAccounts()
    {
        var accounts = accountsJson["accounts"]?.AsObject();
        if (accounts == null || accounts.Count == 0)
        {
            WriteColor("No accounts installed yet. Get cracking!", ConsoleColor.Yellow);
            Pause();
            return;
        }
        WriteColor("Here’s the list of your accounts:", ConsoleColor.Cyan);
        foreach (var kvp in accounts)
        {
            var acc = kvp.Value?.AsObject();
            string username = acc?["username"]?.ToString() ?? "(unknown)";
            Console.WriteLine($"- {username} ({kvp.Key})");
        }
        Pause();
    }

    // validation helpers
    static bool IsValidMinecraftUsername(string? username)
    {
        if (string.IsNullOrEmpty(username)) return false;
        if (username.Length < 3 || username.Length > 16) return false;
        return Regex.IsMatch(username, "^[a-zA-Z0-9_]+$");
    }

    static bool IsValidUUID(string? uuid)
    {
        if (string.IsNullOrEmpty(uuid)) return false;
        return Regex.IsMatch(uuid, "^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$");
    }

    static void WriteColor(string text, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.WriteLine(text);
        Console.ResetColor();
    }

    static void Pause()
    {
        Console.WriteLine("\nPress any key to continue...");
        Console.ReadKey(true);
    }
}
