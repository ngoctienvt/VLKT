using System;
using System.IO;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class PersonalSaveTests
{
    [Fact]
    public void CharacterIdSurvivesDiskAndNetworkAndOldSlotsRemainReadable()
    {
        var old = SaveSystem.DeserializeAndMigrate("""{"PlayerId":"hero","CharacterName":"Hero"}""");
        Assert.Equal(Guid.Empty, old.CharacterId);
        old.CharacterId = Guid.NewGuid();
        var loaded = SaveSystem.DeserializeAndMigrate(SaveSystem.Serialize(old));
        var wire = PersonalSave.Read(NetCodec.Pack(PersonalSave.Snapshot(loaded)), "hero");
        Assert.Equal(old.CharacterId, wire.CharacterId);
    }

    [Fact]
    public void SuggestedNamesAreAccentedUniqueAndValid()
    {
        var used = new System.Collections.Generic.HashSet<string>();
        string current = "";
        for (int i = 0; i < 100; i++)
        {
            string name = CharacterNameValidator.Suggest(current, used.Contains);
            Assert.NotEqual(current, name);
            Assert.Null(CharacterNameValidator.Validate(name));
            Assert.Contains(name, c => c > 127);
            Assert.True(used.Add(CharacterNameValidator.ToPlayerId(name)));
            current = name;
        }
        Assert.Empty(CharacterNameValidator.Suggest(current, _ => true));
        Assert.Equal("tạ thanh phong", CharacterNameValidator.ToPlayerId("Tạ Thanh Phong".Normalize(System.Text.NormalizationForm.FormD)));
    }

    [Fact]
    public void SameNameAcrossMachinesKeepsSeparateProgress()
    {
        string dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            foreach (var level in new[] { 7, 22 })
            {
                string root = Path.Combine(dir, level.ToString());
                var hero = new CharacterSaveData { PlayerId = "kiếm", CharacterName = "Kiếm", Level = level };
                hero.Inventory.AddItem("pot_hp_1", 5);
                var packet = NetCodec.Pack(PersonalSave.Snapshot(hero));
                var restored = PersonalSave.Read(packet, hero.PlayerId);
                Assert.Equal(level, restored.Level);
                Assert.Equal(5, restored.Inventory.Bag.Single().Quantity);
                Assert.Throws<InvalidDataException>(() => PersonalSave.Read(packet, "other"));
                restored.Level++;
                SaveSystem.SaveWithBackup(root, restored);
            }
            foreach (var level in new[] { 7, 22 })
                Assert.Equal(level + 1, SaveSystem.LoadPlayerSave(Path.Combine(dir, level.ToString()), "kiếm")!.Level);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void BrokenMainRecoversLatestBackupAndNeverDowngradesFutureSaves()
    {
        string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var hero = new CharacterSaveData { PlayerId = "_kiếm", CharacterName = "_Kiếm" };
            for (int i = 1; i <= 6; i++)
            {
                hero.Level = i;
                SaveSystem.SaveWithBackup(root, hero);
            }
            string path = Path.Combine(root, hero.PlayerId);
            Assert.Equal(3, Directory.GetFiles(path, "character.bak*.json").Length);
            File.WriteAllText(Path.Combine(path, "character.json"), "{");
            Assert.Equal(5, SaveSystem.LoadPlayerSave(root, hero.PlayerId)!.Level);
            Assert.Equal(5, SaveSlotCatalog.List(root).Single().Level);
            File.WriteAllText(Path.Combine(path, "character.json"), "{\"SaveVersion\":999}");
            Assert.Throws<InvalidDataException>(() => SaveSystem.LoadPlayerSave(root, hero.PlayerId));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public void RejectsCorruptFutureOrUnsafePackets()
    {
        Assert.Throws<InvalidDataException>(() => PersonalSave.Read(Array.Empty<byte>(), ".."));
        Assert.Throws<InvalidDataException>(() => PersonalSave.Read(new byte[PersonalSave.MaxBytes + 1], "hero"));
        var save = new CharacterSaveData { PlayerId = "hero", CharacterName = "Hero", SaveVersion = 999 };
        Assert.Throws<InvalidDataException>(() => PersonalSave.Read(NetCodec.Pack(PersonalSave.Snapshot(save)), "hero"));
        Assert.Throws<InvalidDataException>(() => PersonalSave.Read(NetCodec.Pack("{\"Inventory\":null}"), "hero"));
    }
}
