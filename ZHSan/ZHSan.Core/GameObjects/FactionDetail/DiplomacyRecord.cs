using GameDatas;
using System;

namespace GameObjects.FactionDetail
{
    /// <summary>
    /// 外交记录条目：记录双方重大外交事件与毁约记录
    /// </summary>
    public class DiplomacyRecord
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int Day { get; set; }

        public int Faction1ID { get; set; }
        public int Faction2ID { get; set; }
        public string Faction1Name { get; set; } = string.Empty;
        public string Faction2Name { get; set; } = string.Empty;

        public string Kind { get; set; } = "Deal";
        public string Summary { get; set; } = string.Empty;
        public bool IsBreach { get; set; }
        public int BreakerFactionID { get; set; }

        public DiplomacyRecord() { }

        public DiplomacyRecord(DiplomacyRecordConfig config)
        {
            if (config == null) return;
            Year = config.Year;
            Month = config.Month;
            Day = config.Day;
            Faction1ID = config.Faction1ID;
            Faction2ID = config.Faction2ID;
            Faction1Name = config.Faction1Name ?? string.Empty;
            Faction2Name = config.Faction2Name ?? string.Empty;
            Kind = string.IsNullOrEmpty(config.Kind) ? "Deal" : config.Kind;
            Summary = config.Summary ?? string.Empty;
            IsBreach = config.IsBreach;
            BreakerFactionID = config.BreakerFactionID;
        }

        public DiplomacyRecordConfig ToConfig()
        {
            return new DiplomacyRecordConfig
            {
                Year = Year,
                Month = Month,
                Day = Day,
                Faction1ID = Faction1ID,
                Faction2ID = Faction2ID,
                Faction1Name = Faction1Name,
                Faction2Name = Faction2Name,
                Kind = Kind,
                Summary = Summary,
                IsBreach = IsBreach,
                BreakerFactionID = BreakerFactionID
            };
        }

        public string DateText => $"{Year}年{Month}月{Day}日";

        public int TotalMonths => Year * 12 + Month;

        public bool Involves(int factionId) => Faction1ID == factionId || Faction2ID == factionId;

        public bool InvolvesPair(int factionA, int factionB) =>
            (Faction1ID == factionA && Faction2ID == factionB) ||
            (Faction1ID == factionB && Faction2ID == factionA);

        public string KindDisplayName => Kind switch
        {
            "Alliance" => "结盟",
            "AllianceExpired" => "盟期满",
            "Truce" => "停战",
            "NonAggression" => "互不侵犯",
            "MilitaryPassage" => "借道",
            "Trade" => "通商",
            "Tribute" => "贡赋",
            "JointCampaign" => "共讨",
            "Reinforce" => "援军",
            "Marriage" => "联姻",
            "Captive" => "换俘",
            "Hostage" => "质子",
            "Vassal" => "称臣",
            "War" => "宣战",
            "Denounce" => "声讨",
            "Confer" => "册封",
            "Homage" => "尊奉",
            "Surrender" => "归降",
            "Betrayal" => "毁约",
            "Rebellion" => "叛乱",
            _ => "谈判"
        };
    }
}
