using System.Text.Json;

namespace VLKT.Core;

// A slot is chosen on the local machine. Never build a path from a remote character.
public static class PersonalSave
{
    public const int MaxBytes = 4 * 1024 * 1024;

    private static readonly JsonSerializerOptions Wire = new()
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public static string Snapshot(CharacterSaveData data) => JsonSerializer.Serialize(data, Wire);

    public static CharacterSaveData Read(byte[] packet, string slot)
    {
        if (!CharacterNameValidator.AvailableForJoin(slot, Array.Empty<string>()) || packet.Length > MaxBytes)
            throw new InvalidDataException("Sai ô lưu hoặc kích thước.");
        var json = NetCodec.Unpack(packet, MaxBytes) ?? throw new InvalidDataException("Gói lưu bị lỗi.");
        using var doc = JsonDocument.Parse(json);
        CheckValues(doc.RootElement);
        var data = SaveSystem.DeserializeAndMigrate(json);
        if (data.PlayerId != slot || data.Level < 1 || data.Exp < 0 ||
            string.IsNullOrWhiteSpace(data.CharacterName) || data.CharacterName.Length > 64 ||
            string.IsNullOrEmpty(data.SectId) || string.IsNullOrEmpty(data.Branch) ||
            !CharacterNameValidator.AvailableForJoin(data.ZoneId, Array.Empty<string>()) ||
            Math.Abs(data.PosX) > 100000 || Math.Abs(data.PosZ) > 100000 ||
            data.Inventory.Bag.Concat(data.Inventory.Equipped.Values).Any(i => i == null || string.IsNullOrEmpty(i.ItemId)))
            throw new InvalidDataException("Dữ liệu nhân vật không hợp lệ.");
        return data;
    }

    private static void CheckValues(JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var p in value.EnumerateObject()) CheckValues(p.Value);
                break;
            case JsonValueKind.Array:
                foreach (var item in value.EnumerateArray()) CheckValues(item);
                break;
            case JsonValueKind.Null:
            case JsonValueKind.Number when !double.IsFinite(value.GetDouble()):
                throw new InvalidDataException("Giá trị không hợp lệ.");
        }
    }
}
