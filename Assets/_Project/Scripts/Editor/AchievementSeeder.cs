using UnityEditor;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Achievements;

namespace SurfAndSubmerge.Editor
{
    /// <summary>
    /// Fills the selected AchievementDatabase with the default 50-achievement catalog:
    /// 10 stat families × 5 escalating tiers. Run it once, then tune rows in the inspector —
    /// re-running replaces the whole list.
    /// </summary>
    public static class AchievementSeeder
    {
        private const string MenuPath = "Surf & Submerge/Seed Achievement Database (50)";

        [MenuItem(MenuPath, true)]
        private static bool Validate() => Selection.activeObject is AchievementDatabase;

        [MenuItem(MenuPath)]
        private static void Seed()
        {
            if (Selection.activeObject is not AchievementDatabase database)
                return;

            database.EditorSetAchievements(BuildCatalog());
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AchievementSeeder] Seeded {database.Achievements.Count} achievements into '{database.name}'.", database);
        }

        internal static AchievementDefinition[] BuildCatalog() => new[]
        {
            // Koşular
            Def("runs_1", "İlk Dalga", "İlk koşunu tamamla.", AchievementStat.RunsFinished, 1, Reward.Coins(100)),
            Def("runs_2", "Isınıyorum", "10 koşu tamamla.", AchievementStat.RunsFinished, 10, Reward.Coins(250)),
            Def("runs_3", "Dalga Aşığı", "50 koşu tamamla.", AchievementStat.RunsFinished, 50, Reward.Coins(750)),
            Def("runs_4", "Okyanus Gezgini", "200 koşu tamamla.", AchievementStat.RunsFinished, 200, Reward.Coins(2000)),
            Def("runs_5", "Sörf Efsanesi", "500 koşu tamamla.", AchievementStat.RunsFinished, 500, Reward.Pearls(10)),

            // En iyi skor
            Def("score_1", "Puan Avcısı", "Tek koşuda 1.000 puana ulaş.", AchievementStat.BestScore, 1000, Reward.Coins(100)),
            Def("score_2", "Skor Makinesi", "Tek koşuda 5.000 puana ulaş.", AchievementStat.BestScore, 5000, Reward.Coins(250)),
            Def("score_3", "Dalga Ustası", "Tek koşuda 15.000 puana ulaş.", AchievementStat.BestScore, 15000, Reward.Coins(750)),
            Def("score_4", "Fırtına Binicisi", "Tek koşuda 40.000 puana ulaş.", AchievementStat.BestScore, 40000, Reward.Coins(2000)),
            Def("score_5", "İmkansızı Süren", "Tek koşuda 100.000 puana ulaş.", AchievementStat.BestScore, 100000, Reward.Pearls(15)),

            // Toplam coin
            Def("coins_1", "İlk Kazanç", "Toplam 500 coin kazan.", AchievementStat.CoinsEarned, 500, Reward.Coins(100)),
            Def("coins_2", "Para Basıyor", "Toplam 5.000 coin kazan.", AchievementStat.CoinsEarned, 5000, Reward.Coins(250)),
            Def("coins_3", "Hazine Biriktirici", "Toplam 25.000 coin kazan.", AchievementStat.CoinsEarned, 25000, Reward.Coins(750)),
            Def("coins_4", "Sahil Zengini", "Toplam 100.000 coin kazan.", AchievementStat.CoinsEarned, 100000, Reward.Coins(2000)),
            Def("coins_5", "Okyanus Kralı", "Toplam 500.000 coin kazan.", AchievementStat.CoinsEarned, 500000, Reward.Pearls(15)),

            // Toplanan öğeler
            Def("collect_1", "Toplayıcı", "100 öğe topla.", AchievementStat.CollectiblesCollected, 100, Reward.Coins(100)),
            Def("collect_2", "Eli Uzun", "500 öğe topla.", AchievementStat.CollectiblesCollected, 500, Reward.Coins(250)),
            Def("collect_3", "Mıknatıs Gibi", "2.500 öğe topla.", AchievementStat.CollectiblesCollected, 2500, Reward.Coins(750)),
            Def("collect_4", "Koleksiyoncu", "10.000 öğe topla.", AchievementStat.CollectiblesCollected, 10000, Reward.Coins(2000)),
            Def("collect_5", "Hiçbir Şey Kaçmaz", "50.000 öğe topla.", AchievementStat.CollectiblesCollected, 50000, Reward.Pearls(10)),

            // Güçlendirmeler
            Def("power_1", "Güç Denemesi", "10 güçlendirme kullan.", AchievementStat.PowerUpsActivated, 10, Reward.Coins(100)),
            Def("power_2", "Güçlü Sörfçü", "50 güçlendirme kullan.", AchievementStat.PowerUpsActivated, 50, Reward.Coins(250)),
            Def("power_3", "Güç Bağımlısı", "150 güçlendirme kullan.", AchievementStat.PowerUpsActivated, 150, Reward.Coins(750)),
            Def("power_4", "Süper Şarjlı", "400 güçlendirme kullan.", AchievementStat.PowerUpsActivated, 400, Reward.Coins(2000)),
            Def("power_5", "Durdurulamaz", "1.000 güçlendirme kullan.", AchievementStat.PowerUpsActivated, 1000, Reward.Pearls(10)),

            // Su altı bonusu
            Def("dive_1", "İlk Dalış", "Su altı bonusuna 3 kez gir.", AchievementStat.BonusDives, 3, Reward.Coins(100)),
            Def("dive_2", "Derin Merak", "Su altı bonusuna 15 kez gir.", AchievementStat.BonusDives, 15, Reward.Coins(250)),
            Def("dive_3", "Mercan Dostu", "Su altı bonusuna 50 kez gir.", AchievementStat.BonusDives, 50, Reward.Coins(750)),
            Def("dive_4", "Derinlik Uzmanı", "Su altı bonusuna 150 kez gir.", AchievementStat.BonusDives, 150, Reward.Coins(2000)),
            Def("dive_5", "Okyanusun Çocuğu", "Su altı bonusuna 400 kez gir.", AchievementStat.BonusDives, 400, Reward.Pearls(10)),

            // Tsunami
            Def("tsunami_1", "Dev Dalgadan Kaçış", "1 tsunamiden sağ çık.", AchievementStat.TsunamisSurvived, 1, Reward.Coins(100)),
            Def("tsunami_2", "Soğukkanlı", "5 tsunamiden sağ çık.", AchievementStat.TsunamisSurvived, 5, Reward.Coins(250)),
            Def("tsunami_3", "Fırtına Avcısı", "20 tsunamiden sağ çık.", AchievementStat.TsunamisSurvived, 20, Reward.Coins(750)),
            Def("tsunami_4", "Tsunami Terbiyecisi", "50 tsunamiden sağ çık.", AchievementStat.TsunamisSurvived, 50, Reward.Coins(2000)),
            Def("tsunami_5", "Doğaya Meydan Okuyan", "150 tsunamiden sağ çık.", AchievementStat.TsunamisSurvived, 150, Reward.Pearls(15)),

            // Görevler
            Def("mission_1", "Görev Başı", "5 görev tamamla.", AchievementStat.MissionsCompleted, 5, Reward.Coins(100)),
            Def("mission_2", "Günlük Rutin", "25 görev tamamla.", AchievementStat.MissionsCompleted, 25, Reward.Coins(250)),
            Def("mission_3", "Görev Delisi", "75 görev tamamla.", AchievementStat.MissionsCompleted, 75, Reward.Coins(750)),
            Def("mission_4", "Sözünün Eri", "200 görev tamamla.", AchievementStat.MissionsCompleted, 200, Reward.Coins(2000)),
            Def("mission_5", "Görev Efsanesi", "500 görev tamamla.", AchievementStat.MissionsCompleted, 500, Reward.Pearls(10)),

            // Sahil kasabası
            Def("town_1", "Temel Atıldı", "Kasabada ilk binayı yap.", AchievementStat.TownLevel, 1, Reward.Coins(100)),
            Def("town_2", "Gelişen Sahil", "Kasabayı toplam 5 seviyeye getir.", AchievementStat.TownLevel, 5, Reward.Coins(250)),
            Def("town_3", "Canlanan Kasaba", "Kasabayı toplam 10 seviyeye getir.", AchievementStat.TownLevel, 10, Reward.Coins(750)),
            Def("town_4", "Turist Akını", "Kasabayı toplam 15 seviyeye getir.", AchievementStat.TownLevel, 15, Reward.Coins(2000)),
            Def("town_5", "Sahil Cenneti", "Kasabayı toplam 20 seviyeye getir.", AchievementStat.TownLevel, 20, Reward.Pearls(15)),

            // Lig
            Def("league_1", "Gümüşe Yükseliş", "Gümüş lige yüksel.", AchievementStat.LeagueTier, (int)LeagueTier.Silver, Reward.Coins(250)),
            Def("league_2", "Altın Çağ", "Altın lige yüksel.", AchievementStat.LeagueTier, (int)LeagueTier.Gold, Reward.Coins(500)),
            Def("league_3", "Platin Pençe", "Platin lige yüksel.", AchievementStat.LeagueTier, (int)LeagueTier.Platinum, Reward.Coins(1000)),
            Def("league_4", "Elmas Parıltısı", "Elmas lige yüksel.", AchievementStat.LeagueTier, (int)LeagueTier.Diamond, Reward.Coins(2500)),
            Def("league_5", "Efsaneler Ligi", "Efsane lige yüksel.", AchievementStat.LeagueTier, (int)LeagueTier.Legend, Reward.Pearls(25)),
        };

        private static AchievementDefinition Def(
            string id, string title, string description, AchievementStat stat, int target, Reward reward) =>
            new()
            {
                Id = id,
                Title = title,
                Description = description,
                Stat = stat,
                Target = target,
                Reward = reward
            };
    }
}
