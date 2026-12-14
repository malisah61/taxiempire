using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Taxi
{
    public sealed class SaveStore
    {
        readonly string path;
        readonly RoadGraph graph;
        public bool Recovered { get; private set; }

        public SaveStore(string directory, RoadGraph roads)
        {
            Directory.CreateDirectory(directory);
            path = Path.Combine(directory, "company.json");
            graph = roads;
        }

        static string Hash(string payload)
        {
            using (var sha = SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(payload)));
        }

        public static string Serialize(Company company) => JsonConvert.SerializeObject(company);

        public static Company Deserialize(string payload)
        {
            var json = JObject.Parse(payload);
            int schema = json.Value<int>("version");
            if (schema > 2) throw new NotSupportedException("Save requires a newer game");
            if (schema == 1)
            {
                json["claimed"] = false;
                json["version"] = 2;
            }
            else if (schema != 2) throw new InvalidDataException("Unknown schema");
            if (json["cash"] == null || json["utc"] == null) throw new InvalidDataException("Missing ledger");
            return json.ToObject<Company>();
        }

        Company Read(string file)
        {
            var envelope = JObject.Parse(File.ReadAllText(file));
            string payload = envelope.Value<string>("payload");
            if (payload == null || Hash(payload) != envelope.Value<string>("sha256"))
                throw new InvalidDataException("Invalid checksum");
            var d = Deserialize(payload);
            if (d == null || !d.Valid(graph)) throw new InvalidDataException("Invalid save");
            return d;
        }

        public Company Load()
        {
            bool found = false;
            foreach (string file in new[]{path, path + ".tmp", path + ".bak"})
            {
                if (!File.Exists(file)) continue;
                found = true;
                try
                {
                    var data = Read(file);
                    if (file != path)
                    {
                        if (File.Exists(path)) File.Move(path, path + ".invalid-" + Guid.NewGuid());
                        File.Copy(file, path);
                        Recovered = true;
                    }
                    return data;
                }
                catch (Exception ex) when (ex is JsonException || ex is InvalidDataException ||
                    ex is FormatException || ex is OverflowException || ex is InvalidCastException)
                {
                    // A malformed generation must not replace the previous good one.
                }
            }
            if (found) throw new InvalidDataException("No valid save generation");
            return null;
        }

        public void Save(Company data)
        {
            if (!data.Valid(graph)) throw new InvalidDataException("Invalid company");
            string payload = Serialize(data);
            var envelope = new JObject { ["payload"] = payload, ["sha256"] = Hash(payload) };
            string temp = path + ".tmp";
            byte[] bytes = Encoding.UTF8.GetBytes(envelope.ToString(Formatting.None));
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
        }
    }
}
