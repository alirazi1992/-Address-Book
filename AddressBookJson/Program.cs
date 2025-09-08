using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace AddressBookJson
{
    class Program
    {
        static void Main()
        {
            Console.Title = "Address Book (JSON) - Day 12";
            var store = new AddressBookStore("addressbook.json");
            store.Load();

            while (true)
            {
                ShowMenu();
                switch ((Console.ReadLine() ?? "").Trim())
                {
                    case "1": AddContact(store); break;
                    case "2": ListContacts(store); break;
                    case "3": Search(store); break;
                    case "4": EditContact(store); break;
                    case "5": DeleteContact(store); break;
                    case "6": store.Save(); Notify("Saved ✅"); break;
                    case "0":
                        store.Save();
                        Info("Bye 👋");
                        return;
                    default: Warn("Invalid choice."); break;
                }
            }
        }

        static void ShowMenu()
        {
            Console.WriteLine();
            Console.WriteLine("=== ADDRESS BOOK ===");
            Console.WriteLine("1) Add contact");
            Console.WriteLine("2) List contacts");
            Console.WriteLine("3) Search (name/email/phone)");
            Console.WriteLine("4) Edit contact");
            Console.WriteLine("5) Delete contact");
            Console.WriteLine("6) Save now");
            Console.WriteLine("0) Exit");
            Console.Write("Choose: ");
        }

        // ---------- Actions ----------

        static void AddContact(AddressBookStore store)
        {
            var c = new Contact { Id = Guid.NewGuid(), CreatedAt = DateTime.Now };

            Console.Write("Full name: ");
            c.Name = (Console.ReadLine() ?? "").Trim();
            if (string.IsNullOrWhiteSpace(c.Name)) { Warn("Name is required."); return; }

            Console.Write("Email (optional): ");
            var email = (Console.ReadLine() ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(email) && !IsEmail(email)) { Warn("Invalid email."); return; }
            c.Email = string.IsNullOrWhiteSpace(email) ? null : email;

            Console.Write("Phone (optional, digits/+/-/space): ");
            var phone = (Console.ReadLine() ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(phone) && !IsPhone(phone)) { Warn("Invalid phone."); return; }
            c.Phone = string.IsNullOrWhiteSpace(phone) ? null : phone;

            Console.Write("Address (optional): ");
            var addr = (Console.ReadLine() ?? "").Trim();
            c.Address = string.IsNullOrWhiteSpace(addr) ? null : addr;

            Console.Write("Tags (comma separated, e.g., work,team): ");
            var tagLine = Console.ReadLine() ?? "";
            c.Tags = tagLine.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            .Select(t => t.ToLowerInvariant()).Distinct().ToList();

            store.Items.Add(c);
            store.Save();
            Notify("Added ✅");
        }

        static void ListContacts(AddressBookStore store)
        {
            if (store.Items.Count == 0) { Info("No contacts."); return; }

            var rows = store.Items.OrderBy(x => x.Name).ToList();
            Console.WriteLine("\n#  Name                     Email                      Phone            Tags                 Created");
            Console.WriteLine("--------------------------------------------------------------------------------------------------------------");
            for (int i = 0; i < rows.Count; i++)
            {
                var c = rows[i];
                var tagStr = (c.Tags is { Count: > 0 }) ? string.Join(';', c.Tags) : "—";
                Console.WriteLine($"{i + 1,2} {Trunc(c.Name, 23),-23} {Trunc(c.Email ?? "—", 26),-26} {Trunc(c.Phone ?? "—", 15),-15} {Trunc(tagStr, 20),-20} {c.CreatedAt:g}");
            }
        }

        static void Search(AddressBookStore store)
        {
            Console.Write("Query (name/email/phone): ");
            var q = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(q)) { Warn("Enter something to search."); return; }

            var res = store.Items
                .Where(c =>
                    (c.Name?.ToLowerInvariant().Contains(q) ?? false) ||
                    (c.Email?.ToLowerInvariant().Contains(q) ?? false) ||
                    (c.Phone?.ToLowerInvariant().Contains(q) ?? false))
                .OrderBy(c => c.Name)
                .ToList();

            if (res.Count == 0) { Warn("No matches."); return; }

            Console.WriteLine("\nResults:");
            foreach (var c in res)
            {
                Console.WriteLine($"- {c.Name} | {c.Email ?? "—"} | {c.Phone ?? "—"} | Tags: {(c.Tags.Count > 0 ? string.Join(',', c.Tags) : "—")}");
            }
        }

        static void EditContact(AddressBookStore store)
        {
            if (!TryPickIndex(store, "Edit which contact (number): ", out int idx)) return;
            var c = store.Ordered()[idx];

            Console.WriteLine("Press Enter to keep current value.");
            Console.Write($"Name [{c.Name}]: ");
            var name = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(name)) c.Name = name.Trim();

            Console.Write($"Email [{c.Email ?? "—"}]: ");
            var email = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(email))
            {
                if (!IsEmail(email)) { Warn("Invalid email."); return; }
                c.Email = email.Trim();
            }

            Console.Write($"Phone [{c.Phone ?? "—"}]: ");
            var phone = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(phone))
            {
                if (!IsPhone(phone)) { Warn("Invalid phone."); return; }
                c.Phone = phone.Trim();
            }

            Console.Write($"Address [{c.Address ?? "—"}]: ");
            var addr = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(addr)) c.Address = addr.Trim();

            Console.Write($"Tags (comma) [{(c.Tags.Count > 0 ? string.Join(',', c.Tags) : "—")}]: ");
            var tags = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(tags))
            {
                c.Tags = tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                             .Select(t => t.ToLowerInvariant()).Distinct().ToList();
            }

            store.Save();
            Notify("Updated ✅");
        }

        static void DeleteContact(AddressBookStore store)
        {
            if (!TryPickIndex(store, "Delete which contact (number): ", out int idx)) return;
            var c = store.Ordered()[idx];
            Console.Write($"Are you sure to delete '{c.Name}'? (y/n): ");
            if (!ReadYesNo()) { Info("Cancelled."); return; }

            store.Items.RemoveAll(x => x.Id == c.Id);
            store.Save();
            Notify("Deleted 🗑️");
        }

        // ---------- Helpers ----------

        static bool TryPickIndex(AddressBookStore store, string prompt, out int idx)
        {
            idx = -1;
            if (store.Items.Count == 0) { Warn("No contacts."); return false; }
            ListContacts(store);
            Console.Write(prompt);
            if (int.TryParse(Console.ReadLine(), out int n))
            {
                var max = store.Items.Count;
                if (n >= 1 && n <= max) { idx = n - 1; return true; }
            }
            Warn("Invalid number.");
            return false;
        }

        static bool IsEmail(string email) =>
            Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");

        static bool IsPhone(string phone) =>
            Regex.IsMatch(phone, @"^[\d+\-\s]{5,}$");

        static bool ReadYesNo()
        {
            while (true)
            {
                var s = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
                if (s is "y" or "yes") return true;
                if (s is "n" or "no") return false;
                Warn("Please enter y/n.");
            }
        }

        static string Trunc(string s, int n) => (s ?? "—").Length <= n ? (s ?? "—") : (s ?? "—")[..(n - 1)] + "…";

        static void Warn(string msg) { Console.ForegroundColor = ConsoleColor.Yellow; Console.WriteLine(msg); Console.ResetColor(); }
        static void Notify(string msg) { Console.ForegroundColor = ConsoleColor.Green; Console.WriteLine(msg); Console.ResetColor(); }
        static void Info(string msg) { Console.ForegroundColor = ConsoleColor.Cyan; Console.WriteLine(msg); Console.ResetColor(); }
    }

    // ===== Models & Store =====

    class Contact
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = "";
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public List<string> Tags { get; set; } = new();
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    class AddressBookStore
    {
        public List<Contact> Items { get; set; } = new();
        private readonly string _path;
        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public AddressBookStore(string path) => _path = path;

        public void Load()
        {
            try
            {
                if (!File.Exists(_path)) return;
                var json = File.ReadAllText(_path);
                var loaded = JsonSerializer.Deserialize<List<Contact>>(json, JsonOpts);
                if (loaded != null) Items = loaded;
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"⚠️ Failed to load JSON: {ex.Message}");
                Console.ResetColor();
            }
        }

        public void Save()
        {
            try
            {
                var json = JsonSerializer.Serialize(Items, JsonOpts);
                File.WriteAllText(_path, json);
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"⚠️ Failed to save JSON: {ex.Message}");
                Console.ResetColor();
            }
        }

        public List<Contact> Ordered() => Items.OrderBy(x => x.Name).ToList();
    }
}
