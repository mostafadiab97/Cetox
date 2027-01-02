namespace Cetox.Core.Cleanup;

/// <summary>
/// Whether a file, by its name and its folders, looks like a person's own data: passwords, mail, notes, saved games or a
/// database. A folder that holds one is never called a leftover (DUP-08). Only names are judged, no file is opened, and in
/// doubt the answer is yes: a leftover that is not offered costs some space, a lost password safe cannot be brought back.
/// </summary>
public static class OwnData
{
    /// <param name="folder">The folder that may be a leftover.</param>
    /// <param name="path">A file somewhere inside it.</param>
    public static bool Holds(string folder, string path) => In(folder)(path);

    /// <summary>The same question for many files of one folder: the folder's own name, and each name inside, is judged once.</summary>
    public static Func<string, bool> In(string folder)
    {
        // Paths as text, so the answer is the same on every test machine.
        var top = Parts(folder);
        var name = top.Length == 0 ? "" : top[^1];
        if (HoldsFolder(name) || Programs.Any(p => Plain(name).StartsWith(p, StringComparison.Ordinal))) return _ => true;
        var judged = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        var last = "";
        return path =>
        {
            // Files of one folder follow each other: its names are not asked again.
            var end = path.LastIndexOfAny(['\\', '/']);
            var parent = end < 0 ? "" : path[..end];
            if (parent != last)
            {
                foreach (var part in Parts(parent).Skip(top.Length))
                {
                    if (!judged.TryGetValue(part, out var own)) judged[part] = own = HoldsFolder(part);
                    if (own) return true;
                }
                last = parent;
            }
            return HoldsFile(path[(end + 1)..]);
        };
    }

    private static string[] Parts(string path) => path.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);

    private static bool HoldsFile(string name)
    {
        if (Files.Contains(name)) return true;
        var dot = name.LastIndexOf('.');
        var ending = dot < 0 ? "" : name[dot..];
        if (Endings.Contains(ending) || ending.StartsWith(".sav", StringComparison.OrdinalIgnoreCase)) return true;
        // "save01.dat", "Passwords.txt": a word counts only where data is kept; "save.png" or "mail.dll" are parts of a program.
        return DataEndings.Contains(ending) && HoldsWord(dot < 0 ? name : name[..dot]);
    }

    /// <summary>Some password safes and mailboxes are folders with an ending.</summary>
    private static bool HoldsFolder(string name) => Folders.Contains(Plain(name)) || HoldsWord(name)
        || (name.LastIndexOf('.') is > 0 and var dot && Endings.Contains(name[dot..]));

    /// <summary>"Release notes" are the program's own.</summary>
    private static bool HoldsWord(string name)
    {
        var words = Words(name).ToList();
        return words.Any(w => SaveWords.Contains(w) || (SecretWords.Contains(w) && !(w == "notes" && words.Any(ProgramNotes.Contains))));
    }

    private static readonly HashSet<string> ProgramNotes = Set("release", "patch", "version", "update", "install", "readme", "upgrade");

    private static string Plain(string s) => new(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    /// <summary>"SaveGame_01" gives "save" and "game", and also "savegame": words split at signs, digits and capitals, and the
    /// letters between two signs as one.</summary>
    private static IEnumerable<string> Words(string name)
    {
        var start = 0;
        var whole = 0;
        for (var i = 0; i <= name.Length; i++)
        {
            var ends = i == name.Length || !char.IsLetter(name[i]);
            if (ends || (i > start && char.IsUpper(name[i]) && char.IsLower(name[i - 1])))
            {
                if (i > start) yield return name[start..i].ToLowerInvariant();
                if (ends && whole < start && i > whole) yield return name[whole..i].ToLowerInvariant();
                start = ends ? i + 1 : i;
                if (ends) whole = i + 1;
            }
        }
    }

    private static HashSet<string> Set(params string[] names) => new(names, StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> Endings = Set(
        // databases
        ".sqlite", ".sqlite3", ".sqlitedb", ".db", ".db3", ".mdb", ".accdb", ".realm", ".ldb", ".mdf", ".fdb",
        // password safes, keys and wallets
        ".kdbx", ".kdb", ".wallet", ".walletx", ".psafe3", ".1pux", ".1pif", ".enpassdb", ".opvault", ".agilekeychain", ".keychain", ".keystore", ".jks",
        ".ppk", ".pfx", ".p12", ".gpg", ".pgp", ".kbx", ".ovpn", ".rdp", ".axx", ".hc", ".vc",
        // mail, calendars and contacts
        ".pst", ".ost", ".mbox", ".mbx", ".msf", ".eml", ".emlx", ".msg", ".dbx", ".wab", ".nsf", ".pab", ".mab", ".tbb", ".mbs", ".mai", ".olm", ".ics", ".vcf",
        // notes
        ".one", ".onepkg", ".enex", ".exb", ".snt", ".ctb", ".ctd", ".ctx", ".ctz", ".note", ".notes", ".jex", ".xopp",
        // saved games (".sav", ".save", ".savegame" by their beginning)
        ".ess", ".fos", ".rpgsave", ".rxdata", ".rvdata", ".rvdata2", ".rmmzsave", ".srm", ".dsv", ".es3", ".gci", ".mcr", ".mcd", ".ps2", ".wld", ".plr",
        ".sl2", ".sfs", ".lsv", ".hg", ".ck2", ".ck3", ".eu4", ".hoi4", ".sims3", ".sc4", ".sc2save", ".civ5save", ".civ6save", ".d2s", ".autosave");

    private static readonly HashSet<string> Files = Set(
        // browsers
        "Login Data", "Login Data For Account", "Web Data", "Bookmarks", "Bookmarks.bak", "History", "Cookies", "Local State", "logins.json", "logins-backup.json",
        "key3.db", "signons.txt", "sessionstore.jsonlz4", "prefs.js", "wand.dat", "opcert6.dat", "notes", "bookmarks.html", "bookmarks.adr",
        // keys, wallets, mail and games
        "wallet.dat", "default_wallet", "seed.seco", "id_rsa", "id_dsa", "id_ecdsa", "id_ed25519", "login.keychain", "key.pem", "privkey.pem", "private.pem", "private.key", "accounts.xml", "account.cfg", "filters.xml",
        "level.dat", "persistent", "global.rpgsave", "global.rmmzsave", "sitemanager.xml", "session.xml");

    /// <summary>Endings of files that can hold any data; here the words of the name count.</summary>
    private static readonly HashSet<string> DataEndings = Set("", ".dat", ".data", ".bin", ".json", ".xml", ".txt", ".csv", ".bak", ".old", ".ini", ".cfg", ".zip", ".slot",
        ".doc", ".docx", ".xls", ".xlsx", ".odt", ".ods", ".pdf", ".rtf", ".md", ".html", ".htm", ".pem", ".key");

    private static readonly HashSet<string> SaveWords = Set(
        "save", "saves", "saved", "savegame", "savegames", "savedgame", "savedgames", "savedata", "savefile", "savefiles", "saveslot", "saveslots", "savestate",
        "savestates", "autosave", "autosaves", "quicksave", "quicksaves", "gamesave", "gamesaves", "gamestate", "memcard", "memcards",
        "spielstand", "spielstände", "spielstaende", "speicherstand", "speicherstände", "speicherstaende", "sauvegarde", "sauvegardes", "partidas", "salvataggi");

    private static readonly HashSet<string> SecretWords = Set(
        "password", "passwords", "passwort", "passwörter", "passwoerter", "kennwort", "kennwörter", "kennwoerter", "login", "logins", "credential", "credentials",
        "wallet", "wallets", "vault", "keychain", "keyring", "secret", "secrets", "bookmark", "bookmarks", "lesezeichen", "contacts", "kontakte", "notes", "notizen",
        "mail", "mails", "email", "emails", "mailbox", "inbox", "outbox", "sent", "drafts", "posteingang", "postausgang", "gesendet", "entwürfe", "entwuerfe", "addressbook", "adressbuch");

    /// <summary>Whole folder names, letters and digits only.</summary>
    private static readonly HashSet<string> Folders = Set(
        // browsers and apps built on one: their data lies in databases without an ending
        "userdata", "profiles", "profile", "indexeddb", "localstorage", "databases", "database", "filesystem",
        // mail
        "inbox", "outbox", "sent", "drafts", "posteingang", "postausgang", "gesendet", "entwürfe", "entwuerfe", "post",
        "mail", "mails", "imapmail", "localfolders", "mailbox", "mailboxes", "email", "emails", "maildir", "messages", "addressbook", "contacts", "kontakte",
        // passwords and wallets
        "wallet", "wallets", "vault", "vaults", "keystore", "keystores", "keyring", "keychain", "gnupg", "ssh", "password", "passwords", "passwörter", "passwoerter", "kennwörter",
        "credentials", "opvault",
        // notes and unsaved texts
        "note", "notes", "notizen", "notebooks", "notebook", "backup", "backups", "sicherung", "sicherungen", "autorecover", "documents", "dokumente",
        // games
        "slots", "worlds", "playerdata", "playerprofiles", "characters", "remote");

    /// <summary>The beginning of folder names of programs that keep nothing else but a person's own data, or hide it in files of
    /// any name.</summary>
    private static readonly string[] Programs =
    [
        "thunderbird", "emclient", "mailbird", "postbox", "thebat", "foxmail", "incredimail", "operamail", "seamonkey", "betterbird", "claws",
        "bravesoftware", "vivaldi", "operasoftware", "chromium", "librewolf", "waterfox", "palemoon", "moonchildproductions", "yandex", "torbrowser", "floorp",
        "1password", "agilebits", "bitwarden", "keepass", "dashlane", "lastpass", "enpass", "nordpass", "roboform", "passwordsafe", "protonpass", "authy", "keeper", "stickypassword",
        "electrum", "exodus", "bitcoin", "litecoin", "dogecoin", "ethereum", "monero", "ledgerlive", "trezor", "atomic", "wasabi", "metamask",
        "evernote", "joplin", "simplenote", "obsidian", "standardnotes", "notepad", "zettlr", "logseq", "notion", "cherrytree", "zim", "onenote", "trilium", "anytype", "typora",
        "signal", "telegram", "whatsapp", "element", "threema", "viber", "skype", "zotero", "mendeley", "anki", "calibre",
        "minecraft", "prismlauncher", "multimc", "terraria", "stardewvalley", "factorio", "larianstudios", "eldenring", "darksouls", "sekiro", "dolphinemulator", "yuzu",
        "ryujinx", "pcsx2", "rpcs3", "ppsspp", "retroarch", "desmume", "citra", "filezilla", "winscp",
    ];
}
