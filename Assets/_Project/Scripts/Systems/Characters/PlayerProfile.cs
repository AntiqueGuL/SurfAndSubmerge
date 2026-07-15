using System;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Systems.Characters
{
    /// <summary>
    /// The player's one custom surfer, created by the first-run overlay: a name plus a
    /// boy/girl body choice. Persisted through <see cref="ISaveManager"/> under one key, so
    /// its existence doubles as the "has onboarded" flag. The two custom character ids live
    /// here because the overlay, the roster panel and the editor content setup all need to
    /// agree on them without sharing scene references.
    /// </summary>
    public static class PlayerProfile
    {
        public const string SaveKey = "profile";

        /// <summary>Catalog id of the custom boy surfer definition.</summary>
        public const string BoyId = "custom_boy";

        /// <summary>Catalog id of the custom girl surfer definition.</summary>
        public const string GirlId = "custom_girl";

        [Serializable]
        public struct Data
        {
            public string Username;
            public bool IsFemale;

            public string CharacterId => IsFemale ? GirlId : BoyId;
        }

        public static bool IsCustomId(string id) => id == BoyId || id == GirlId;

        public static bool TryLoad(out Data data)
        {
            data = default;
            if (!ServiceLocator.TryGet<ISaveManager>(out var saves) || !saves.HasKey(SaveKey))
                return false;

            data = saves.Load<Data>(SaveKey);
            return !string.IsNullOrEmpty(data.Username);
        }

        public static void Save(Data data)
        {
            if (!ServiceLocator.TryGet<ISaveManager>(out var saves))
                return;

            saves.Save(SaveKey, data);
            saves.Flush(); // onboarding happens once — never lose it to an app kill
        }
    }
}
