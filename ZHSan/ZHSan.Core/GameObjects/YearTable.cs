using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using Platforms;
using Tools;
using GameManager;
using GameObjects.PersonDetail;
using System.Linq;

namespace GameObjects
{
    [DataContract]
    public class YearTable
    {
        [DataMember]
        private Dictionary<string, string> yearTableStrings;

        private List<YearTableEntry> yearTableEntries = new();

        public void Init(List<YearTableEntry> yearTableEntryList)
        {
            //TextReader tr = new StreamReader("Content/Data/yearTableStrings.txt");

            yearTableStrings = new Dictionary<string, string>();
            yearTableEntries = yearTableEntryList;

            var fileName = "Content/Data/yearTableStrings.txt";

            var lines = Platform.Current.LoadTexts(fileName).NullToEmptyList();

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                int sep = line.IndexOf(' ');
                if (sep <= 0) continue;
                yearTableStrings[line.Substring(0, sep)] = line.Substring(sep + 1);
            }

            //while (tr.Peek() >= 0)
            //{
            //    String line = tr.ReadLine();
            //    yearTableStrings[line.Substring(0, line.IndexOf(' '))] = line.Substring(line.IndexOf(' ') + 1);
            //}
        }

        private int GetNewId()
        {
            return yearTableEntries.Count == 0 ? 0 : yearTableEntries[^1].ID + 1;
        }
        
        public void addTableEntry(GameDate date, List<Faction> factions, string content, bool global)
        {
            yearTableEntries.Add(new YearTableEntry(GetNewId(), date, factions, content, global));
        }

        public void addTableEntry(int id, GameDate date, List<Faction> factions, string content, bool global)
        {
            yearTableEntries.Add(new YearTableEntry(id, date, factions, content, global));
        }

        public void AddTableEntry(YearTableEntry entry)
        {
            yearTableEntries.Add(entry);
        }

        public List<YearTableEntry> GetYearTableEntries()
        {
            return yearTableEntries;
        }

        public List<YearTableEntry> GetFactionYearTable(Faction faction)
        {
            var result = new List<YearTableEntry>();

            foreach (var yearTableEntry in yearTableEntries.ToArray())
            {
                if (yearTableEntry.Factions.Contains(faction))
                {
                    result.Add(yearTableEntry);
                }
            }
            return result;
        }

        public List<YearTableEntry> GetFactionYearTableRecentYears(Faction faction, int year)
        {
            var result = new List<YearTableEntry>();

            foreach (var yearTableEntry in yearTableEntries.ToArray())
            {
                if ((yearTableEntry.IsGloballyKnown || yearTableEntry.Factions.Contains(faction) || Session.GlobalVariables.SkyEye) 
                    && yearTableEntry.Date.Year > year)
                {
                    result.Add(yearTableEntry);
                }
            }
            return result;
        }

        private static readonly Regex DeathAgeClauseRegex =
            new(@"[，,]\s*(?:终年|終年|享年|年)\s*-?\d+\s*[岁歲]", RegexOptions.Compiled);

        /// <summary>
        /// 与 Person.DisplayedAge / 人物履历时间轴保持一致：仅在开启“年龄有效”且武将非不老不死时显示真实年龄
        /// </summary>
        public static bool ShouldShowAge(Person p)
        {
            return p != null && !p.Immortal && Session.GlobalVariables.PersonNaturalDeath == true;
        }

        /// <summary>
        /// 去除死讯文本中附带的“，终年/享年/年XX岁”子句（用于年龄无效或不老不死武将，同时兼容旧存档展示）
        /// </summary>
        public static string StripDeathAgeClause(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return DeathAgeClauseRegex.Replace(text, string.Empty);
        }

        private static string StripDeathAgeIfHidden(string text, Person p)
        {
            return ShouldShowAge(p) ? text : StripDeathAgeClause(text);
        }

        private string FormatTemplate(string key, string fallback, params object[] args)
        {
            string fmt = (yearTableStrings != null && yearTableStrings.TryGetValue(key, out var s) && !string.IsNullOrEmpty(s))
                ? s
                : fallback;
            try
            {
                return string.Format(fmt, args);
            }
            catch (FormatException)
            {
                return string.Format(fallback, args);
            }
        }

        private static string FormatFactionPrefix(Faction faction)
        {
            return faction == null || string.IsNullOrEmpty(faction.Name) ? "" : faction.Name + "军";
        }

        private static string FormatOfficeFullTitle(Architecture arch, string officeTitle)
        {
            string archName = arch?.Name ?? "";
            string title = string.IsNullOrWhiteSpace(officeTitle) || officeTitle == "----" ? "县令" : officeTitle;
            if (string.IsNullOrEmpty(archName)) return title;
            if (title == "京尹") return archName + "尹";
            if (archName.EndsWith("县", StringComparison.Ordinal) && title == "县令") return archName + "令";
            if (archName.EndsWith("关", StringComparison.Ordinal) && title.StartsWith("关", StringComparison.Ordinal)) return archName + title.Substring(1);
            if (archName.EndsWith("港", StringComparison.Ordinal) && title.StartsWith("港", StringComparison.Ordinal)) return archName + title.Substring(1);
            return archName + title;
        }

        public void addPersonInGameBiography(Person p, GameDate date, string content)
        {
            if (p == null || date == null || string.IsNullOrWhiteSpace(content)) return;
            // 无名盗贼无需记录人物履历
            if (p.Identity() == 0) return;

            if (p.PersonBiography == null)
            {
                var biography = new Biography
                {
                    ID = p.ID,
                    FactionColor = 52,
                };
                biography.AddBasicMilitaryKinds();

                p.PersonBiography = biography;
                Session.Current.Scenario.AllBiographies.Add(biography.ID, biography);
            }

            string prefix = date.Year + "年" + date.Month + "月：";
            string fullLine = prefix + content.Trim();
            string existing = p.PersonBiography.InGame;

            if (!string.IsNullOrEmpty(existing))
            {
                // 同年月内避免写入完全相同的重复条目
                foreach (var raw in existing.Split('\n'))
                {
                    string line = raw.Trim();
                    if (line.Length == 0) continue;
                    if (!line.StartsWith(prefix, StringComparison.Ordinal)) break;
                    if (line == fullLine) return;
                }
                p.PersonBiography.InGame = fullLine + '\n' + existing;
            }
            else
            {
                p.PersonBiography.InGame = fullLine;
            }
        }

        public static List<Faction> composeFactionList(params Faction[] factions)
        {
            var result = new List<Faction>();

            foreach (var faction in factions)
            {
                if (faction != null)
                {
                    result.Add(faction);
                }
            }
            return result;
        }

        public void addOccupyEntry(GameDate date, Troop occupier, Architecture occupied)
        {
            if (occupied.BelongedFaction != null)
            {
                this.addTableEntry(date, composeFactionList(occupier.BelongedFaction, occupied.BelongedFaction),
                    String.Format(yearTableStrings["occupy"], occupier.BelongedFaction.Name, occupier.DisplayName, occupied.BelongedFaction.Name,
                        occupied.Name), true);
                this.addPersonInGameBiography(occupier.Leader, date, String.Format(yearTableStrings["occupy_p"], occupier.BelongedFaction.Name,
                    occupier.DisplayName, occupied.BelongedFaction.Name, occupied.Name));
            }
            else
            {
                this.addTableEntry(date, composeFactionList(occupier.BelongedFaction, occupied.BelongedFaction),
                    String.Format(yearTableStrings["occupyEmpty"], occupier.BelongedFaction.Name, occupier.DisplayName,
                        occupied.Name), true);
                this.addPersonInGameBiography(occupier.Leader, date, String.Format(yearTableStrings["occupyEmpty_p"], occupier.BelongedFaction.Name,
                    occupier.DisplayName, occupied.Name));
            }
        }

        public void addFactionTechniqueCompletedEntry(GameDate date, Faction f, FactionDetail.Technique t)
        {
            /*
            this.addTableEntry(date, composeFactionList(f),
                String.Format(yearTableStrings["upgradeTechniqueCompleted"], f.Name, t.Name), false);
             * */
        }

        public void addKingDeathEntry(GameDate date, Person p, Faction oldFaction)
        {
            this.addTableEntry(date, composeFactionList(oldFaction),
                StripDeathAgeIfHidden(String.Format(yearTableStrings["kingDeath"], oldFaction.Name, p.Name, p.Age), p), true);
            this.addPersonInGameBiography(oldFaction.Leader, date,
                StripDeathAgeIfHidden(String.Format(yearTableStrings["kingDeath_p"], oldFaction.Name, p.Name, p.Age), p));
        }

        public void addChangeKingEntry(GameDate date, Person p, Faction oldFaction, Person oldLeader)
        {
            this.addTableEntry(date, composeFactionList(oldFaction),
                String.Format(yearTableStrings["changeKing"], oldFaction.Name, p.Name, oldLeader.Name), true);
            this.addPersonInGameBiography(p, date,
                String.Format(yearTableStrings["changeKing_p"], oldFaction.Name, p.Name, oldLeader.Name));
        }

        public void addChangeFactionEntry(GameDate date, Faction oldFaction, Faction newFaction)
        {
            this.addTableEntry(date, composeFactionList(oldFaction, newFaction),
                FormatTemplate("changeFaction", "{0}军与{1}军合并了。", newFaction.Name, oldFaction.Name, oldFaction.Leader.Name), true);
            this.addPersonInGameBiography(newFaction.Leader, date,
                FormatTemplate("mergeFaction_p", "任{0}军君主时，收编{2}所部{1}军。", newFaction.Name, oldFaction.Name, oldFaction.Leader.Name));
        }

        public void addFactionDestroyedEntry(GameDate date, Faction f)
        {
            this.addTableEntry(date, composeFactionList(f), String.Format(yearTableStrings["factionDestroyed"], f.Name), true);
            this.addPersonInGameBiography(f.Leader, date, String.Format(yearTableStrings["factionDestroyed_p"], f.Name));
        }

        public void addChangeCapitalEntry(GameDate date, Faction f, Architecture newCapital)
        {
            this.addTableEntry(date, composeFactionList(f),
                String.Format(yearTableStrings["changeCapital"], f.Name, newCapital.Name), true);
        }

        public void addNewFactionEntry(GameDate date, Faction oldFaction, Faction newFaction, Architecture foundLocation)
        {
            if (oldFaction != null)
            {
                this.addTableEntry(date, composeFactionList(oldFaction, newFaction),
                    String.Format(yearTableStrings["newFaction"], newFaction.Leader, oldFaction.Name, foundLocation.Name, newFaction.Name), true);
                this.addPersonInGameBiography(newFaction.Leader, date,
                    String.Format(yearTableStrings["newFaction_p"], newFaction.Leader, oldFaction.Name, foundLocation.Name, newFaction.Name));
            }
            else
            {
                this.addTableEntry(date, composeFactionList(oldFaction, newFaction),
                    String.Format(yearTableStrings["newFactionOnEmpty"], newFaction.Leader, foundLocation.Name, newFaction.Name), true);
                this.addPersonInGameBiography(newFaction.Leader, date,
                    String.Format(yearTableStrings["newFactionOnEmpty_p"], newFaction.Leader, foundLocation.Name, newFaction.Name));
            }
        }

        public void addSelfBecomeEmperorEntry(GameDate date, Faction f)
        {
            this.addTableEntry(date, composeFactionList(f),
                String.Format(yearTableStrings["selfBecomeEmperor"], f.Name, f.Leader.Name), true);
            this.addPersonInGameBiography(f.Leader, date,
                String.Format(yearTableStrings["selfBecomeEmperor_p"], f.Name, f.Leader.Name));
        }

        public void addBecomeEmperorLegallyEntry(GameDate date, Person oldEmperor, Faction f)
        {
            this.addTableEntry(date, composeFactionList(f),
                String.Format(yearTableStrings["becomeEmperorLegally"], oldEmperor.Name, f.Name, f.Leader.Name), true);
            this.addPersonInGameBiography(f.Leader, date,
                String.Format(yearTableStrings["becomeEmperorLegally_p"], oldEmperor.Name, f.Name, f.Leader.Name));
        }

        public void addExecuteEntry(GameDate date, Person executor, Person executed, Faction oldFaction)
        {
            if (executed.BelongedFaction != null && oldFaction != null)
            {
                this.addTableEntry(date, composeFactionList(executor.BelongedFaction, oldFaction),
                    StripDeathAgeIfHidden(String.Format(yearTableStrings["execute"], executor.Name, oldFaction.Name, executed.Name, executed.Age), executed), true);
                this.addPersonInGameBiography(executor, date,
                    String.Format(yearTableStrings["execute_p"], executor.Name, oldFaction.Name, executed.Name, executed.Age));
                this.addPersonInGameBiography(executed, date,
                    StripDeathAgeIfHidden(String.Format(yearTableStrings["execute_q"], executor.Name, oldFaction.Name, executed.Name, executed.Age), executed));
            }
            else
            {
                this.addTableEntry(date, composeFactionList(executor.BelongedFaction),
                    StripDeathAgeIfHidden(String.Format(yearTableStrings["executeNoFaction"], executor.Name, executed.Name, executed.Age), executed), true);
                this.addPersonInGameBiography(executor, date,
                    String.Format(yearTableStrings["executeNoFaction_p"], executor.Name, executed.Name, executed.Age));
                this.addPersonInGameBiography(executed, date,
                    StripDeathAgeIfHidden(String.Format(yearTableStrings["executeNoFaction_q"], executor.Name, executed.Name, executed.Age), executed));
            }
        }

        public void addAssassinateEntry(GameDate date, Person killer, Person killed)
        {
            string killedFactionName = killed.BelongedFaction == null ? "" : killed.BelongedFaction.Name;
            string killerFactionName = killer.BelongedFaction == null ? "" : killer.BelongedFaction.Name;
            string locName = killed.BelongedArchitecture?.Name ?? "";
            this.addTableEntry(date, composeFactionList(killer.BelongedFaction, killed.BelongedFaction),
                StripDeathAgeIfHidden(FormatTemplate("assassinate", "{0}军的{1}在{2}被{3}军的{4}暗杀了，终年{5}岁。", killedFactionName, killed.Name, locName, killerFactionName, killer.Name, killed.Age), killed), true);
            this.addPersonInGameBiography(killer, date,
                FormatTemplate("assassinate_p", "于{2}暗杀{0}{1}。", FormatFactionPrefix(killed.BelongedFaction), killed.Name, locName, FormatFactionPrefix(killer.BelongedFaction), killer.Name, killed.Age));
            this.addPersonInGameBiography(killed, date,
                StripDeathAgeIfHidden(FormatTemplate("assassinate_q", "于{2}遭{4}刺杀身亡，年{5}岁。", FormatFactionPrefix(killed.BelongedFaction), killed.Name, locName, FormatFactionPrefix(killer.BelongedFaction), killer.Name, killed.Age), killed));
        }

        public void addReverseAssassinateEntry(GameDate date, Person killer, Person killed)
        {
            string killedFactionName = killed.BelongedFaction?.Name ?? "";
            string killerFactionName = killer.BelongedFaction?.Name ?? "";
            string locName = killed.BelongedArchitecture?.Name ?? "";
            this.addTableEntry(date, composeFactionList(killer.BelongedFaction, killed.BelongedFaction),
                StripDeathAgeIfHidden(FormatTemplate("reverse_assassinate", "{0}军的{1}在{2}对{3}军的{4}的暗杀行动失败了，而且反被杀害了，终年{5}岁。", killedFactionName, killed.Name, locName, killerFactionName, killer.Name, killer.Age), killer), true);
            this.addPersonInGameBiography(killer, date,
                StripDeathAgeIfHidden(FormatTemplate("reverse_assassinate_p", "于{2}行刺{3}{4}失手，反遭格杀，年{5}岁。", FormatFactionPrefix(killed.BelongedFaction), killed.Name, locName, FormatFactionPrefix(killer.BelongedFaction), killer.Name, killer.Age), killer));
            this.addPersonInGameBiography(killed, date,
                FormatTemplate("reverse_assassinate_q", "于{2}识破{0}{1}行刺，反杀之。", FormatFactionPrefix(killed.BelongedFaction), killed.Name, locName, FormatFactionPrefix(killer.BelongedFaction), killer.Name, killer.Age));
        }

        public void addChildrenBornEntry(GameDate date, Person factionLeader, Person feizi, Person born)
        {
            Faction faction = factionLeader.BelongedFaction;
            if (faction == null)
            {
                if (factionLeader.BelongedArchitecture != null)
                {
                    faction = factionLeader.BelongedArchitecture.BelongedFaction;
                }
                else if (factionLeader.BelongedTroop != null)
                {
                    faction = factionLeader.BelongedTroop.BelongedFaction;
                }
            }
            if (faction != null)
            {
                this.addTableEntry(date, composeFactionList(faction),
                    String.Format(yearTableStrings["childrenBorn"], faction.Name, factionLeader.Name, feizi.Name, (born.Sex ? "女" : "子"), born.Name), false);
                this.addPersonInGameBiography(factionLeader, date,
                    String.Format(yearTableStrings["childrenBorn_p"], faction.Name, factionLeader.Name, feizi.Name, (born.Sex ? "女" : "子"), born.Name));
                this.addPersonInGameBiography(feizi, date,
                    String.Format(yearTableStrings["childrenBorn_q"], faction.Name, factionLeader.Name, feizi.Name, (born.Sex ? "女" : "子"), born.Name));
            }
            else
            {
                this.addPersonInGameBiography(factionLeader, date,
                    String.Format(yearTableStrings["childrenBorn_p"], "", factionLeader.Name, feizi.Name, (born.Sex ? "女" : "子"), born.Name));
                this.addPersonInGameBiography(feizi, date,
                    String.Format(yearTableStrings["childrenBorn_q"], "", factionLeader.Name, feizi.Name, (born.Sex ? "女" : "子"), born.Name));
            }
        }

        public void addGameEndWithUniteEntry(GameDate date, Faction f)
        {
            this.addTableEntry(date, composeFactionList(f),
                String.Format(yearTableStrings["gameEndWithUnite"], f.Name, f.Leader.Name), true);
            this.addPersonInGameBiography(f.Leader, date,
                String.Format(yearTableStrings["gameEndWithUnite_p"], f.Name, f.Leader.Name));
        }

        public void addAdvanceGuanjueEntry(GameDate date, Faction f, OfficialTitleKind officialTitleKind)
        {
            this.addTableEntry(date, composeFactionList(f),
                String.Format(yearTableStrings["advanceGuanjue"], f.Name, officialTitleKind.Name), true);
            this.addPersonInGameBiography(f.Leader, date,
                String.Format(yearTableStrings["advanceGuanjue_p"], f.Name, officialTitleKind.Name));
        }

        public void addSelfAdvanceGuanjueEntry(GameDate date, Faction f, OfficialTitleKind officialTitleKind)
        {
            this.addTableEntry(date, composeFactionList(f),
                String.Format(yearTableStrings["selfAdvanceGuanjue"], f.Name, officialTitleKind.Name), true);
            this.addPersonInGameBiography(f.Leader, date,
                String.Format(yearTableStrings["selfAdvanceGuanjue_p"], f.Name, officialTitleKind.Name));
        }

        public void addCreateSpouseEntry(GameDate date, Person p1, Person p2)
        {
            this.addTableEntry(date, composeFactionList(p1.BelongedFaction, p2.BelongedFaction),
                String.Format(yearTableStrings["createSpouse"], p1.Name, p2.Name), false);
            this.addPersonInGameBiography(p1, date,
                String.Format(yearTableStrings["createSpouse_p"], p1.Name, p2.Name));
            this.addPersonInGameBiography(p2, date,
                String.Format(yearTableStrings["createSpouse_q"], p1.Name, p2.Name));
        }

        public void addCreateBrotherEntry(GameDate date, Person p1, Person p2)
        {
            this.addTableEntry(date, composeFactionList(p1.BelongedFaction, p2.BelongedFaction),
                String.Format(yearTableStrings["createBrother"], p1.Name, p2.Name), false);
            this.addPersonInGameBiography(p1, date,
                String.Format(yearTableStrings["createBrother_p"], p1.Name, p2.Name));
            this.addPersonInGameBiography(p2, date,
                String.Format(yearTableStrings["createBrother_q"], p1.Name, p2.Name));
        }

        public void addCreateSisterEntry(GameDate date, Person p1, Person p2)
        {
            this.addTableEntry(date, composeFactionList(p1.BelongedFaction, p2.BelongedFaction),
                String.Format(yearTableStrings["createSister"], p1.Name, p2.Name), false);
            this.addPersonInGameBiography(p1, date,
                String.Format(yearTableStrings["createSister_p"], p1.Name, p2.Name));
            this.addPersonInGameBiography(p2, date,
                String.Format(yearTableStrings["createSister_q"], p1.Name, p2.Name));
        }

        public void addPersonDeathEntry(GameDate date, Person p)
        {
            String location = "";
            if (p.BelongedArchitecture != null)
            {
                location = p.BelongedArchitecture.Name;
            }
            else if (p.BelongedTroop != null)
            {
                location = p.BelongedTroop.Name;
            }
            this.addTableEntry(date, composeFactionList(p.BelongedFaction),
                StripDeathAgeIfHidden(FormatTemplate("personDeath", "{0}在{1}离开了人世，终年{2}岁。", p.Name, location, p.Age), p), true);
            string bio = string.IsNullOrEmpty(location)
                ? FormatTemplate("personDeathNoLoc_p", "辞世，享年{2}岁。", p.Name, location, p.Age)
                : FormatTemplate("personDeath_p", "于{1}辞世，享年{2}岁。", p.Name, location, p.Age);
            this.addPersonInGameBiography(p, date, StripDeathAgeIfHidden(bio, p));
        }

        public void addKilledInBattleEntry(GameDate date, Person killer, Person killed)
        {
            String killerFaction = killer.BelongedFaction == null ? "" : killer.BelongedFaction.Name;
            String killedFaction = killed.BelongedFaction == null ? "" : killed.BelongedFaction.Name;
            this.addTableEntry(date, composeFactionList(killer.BelongedFaction, killed.BelongedFaction),
                StripDeathAgeIfHidden(FormatTemplate("personKilledInBattle", "{0}军的{1}被{2}军的{3}突击，战死了。", killedFaction, killed.Name, killerFaction, killer.Name, killed.Age), killed), true);
            this.addPersonInGameBiography(killer, date,
                FormatTemplate("personKilledInBattle_p", "阵前突击{0}{1}，斩之于沙场。", FormatFactionPrefix(killed.BelongedFaction), killed.Name, FormatFactionPrefix(killer.BelongedFaction), killer.Name, killed.Age));
            this.addPersonInGameBiography(killed, date,
                StripDeathAgeIfHidden(FormatTemplate("personKilledInBattle_q", "遭{2}{3}突击阵亡，年{4}岁。", FormatFactionPrefix(killed.BelongedFaction), killed.Name, FormatFactionPrefix(killer.BelongedFaction), killer.Name, killed.Age), killed));
        }

        public void addDefeatedManyTroopsEntry(GameDate date, Person p, int count)
        {
            if ((count < 100 && count % 10 == 0) || count % 50 == 0)
            {
                this.addTableEntry(date, composeFactionList(p.BelongedFaction),
                    String.Format(yearTableStrings["defeatedManyTroops"], p.Name, count), false);
                this.addPersonInGameBiography(p, date,
                    String.Format(yearTableStrings["defeatedManyTroops_p"], p.Name, count));
            }
        }

        public void addGrownBecomeAvailableEntry(GameDate date, Person p)
        {
            if (p.LocationArchitecture != null)
            {
                if (p.BelongedFaction == null)
                {
                    this.addTableEntry(date, composeFactionList(p.BelongedFaction),
                        String.Format(yearTableStrings["grownBecomeAvailabeNoFaction"], p.Name, p.LocationArchitecture.Name), false);
                    this.addPersonInGameBiography(p, date,
                        String.Format(yearTableStrings["grownBecomeAvailabeNoFaction_p"], p.Name, p.LocationArchitecture.Name));
                }
                else
                {
                    this.addTableEntry(date, composeFactionList(p.BelongedFaction),
                        String.Format(yearTableStrings["grownBecomeAvailable"], p.Name, p.LocationArchitecture.Name, p.BelongedFaction.Name), false);
                    this.addPersonInGameBiography(p, date,
                        String.Format(yearTableStrings["grownBecomeAvailable_p"], p.Name, p.LocationArchitecture.Name, p.BelongedFaction.Name));
                }
            }
        }

        public void addBecomePrincessEntry(GameDate date, Person p, Person leader)
        {
            this.addTableEntry(date, composeFactionList(p.BelongedFaction),
                String.Format(yearTableStrings["becomePrincess"], p.Name, p.BelongedArchitecture.Name, leader.Name), false);
            this.addPersonInGameBiography(p, date,
                String.Format(yearTableStrings["becomePrincess_p"], p.Name, p.BelongedArchitecture.Name, leader.Name));
            this.addPersonInGameBiography(leader, date,
                String.Format(yearTableStrings["becomePrincess_q"], p.Name, p.BelongedArchitecture.Name, leader.Name));
        }

        public void addReleaseFromPrincessEntry(GameDate date, Person p, Person leader)
        {
            this.addTableEntry(date, composeFactionList(p.BelongedFaction),
                String.Format(yearTableStrings["releaseFromPrincess"], p.Name, p.BelongedArchitecture.Name, leader.Name), false);
            this.addPersonInGameBiography(p, date,
                String.Format(yearTableStrings["releaseFromPrincess_p"], p.Name, p.BelongedArchitecture.Name, leader.Name));
            this.addPersonInGameBiography(leader, date,
                String.Format(yearTableStrings["releaseFromPrincess_q"], p.Name, p.BelongedArchitecture.Name, leader.Name));
        }

        public void addSelectPrinceEntry(GameDate date, Person p, Person leader)//立储
        {
            string archName = p.BelongedArchitecture?.Name ?? "";
            string factionName = p.BelongedFaction?.Name ?? leader.BelongedFaction?.Name ?? leader.Name;
            this.addTableEntry(date, composeFactionList(p.BelongedFaction),
                FormatTemplate("selectPrince", "{0}在{1}被{2}立为储君了。", p.Name, archName, leader.Name), false);
            this.addPersonInGameBiography(p, date,
                FormatTemplate("selectPrince_p", "为{1}立为{2}军储君。", p.Name, leader.Name, factionName));
            this.addPersonInGameBiography(leader, date,
                FormatTemplate("selectPrince_q", "任君主时，立{0}为储君。", p.Name, leader.Name, factionName));
        }

        public void addAppointMayorEntry(GameDate date, Person p, Person leader, Architecture targetArch = null)//地方主官
        {
            var arch = targetArch ?? p?.LocationArchitecture ?? p?.BelongedArchitecture;
            if (p == null || leader == null || arch == null) return;
            string officeTitle = string.IsNullOrWhiteSpace(arch.GovernorOfficeTitle) || arch.GovernorOfficeTitle == "----"
                ? "县令"
                : arch.GovernorOfficeTitle;
            string fullOffice = FormatOfficeFullTitle(arch, officeTitle);
            this.addTableEntry(date, composeFactionList(p.BelongedFaction),
                FormatTemplate("appointMayor", "{0}在{1}被{2}任命为{3}。", p.Name, arch.Name, leader.Name, officeTitle), false);

            string bioText = FormatTemplate("appointMayor_p", "受{2}委任，出任{3}。", p.Name, arch.Name, leader.Name, fullOffice);
            // 降噪：如果最新一条履历已经是同一任职，跳过；同月内若频繁改任地方主官，仅保留最新一次
            string existing = p.PersonBiography?.InGame;
            if (!string.IsNullOrEmpty(existing))
            {
                var lines = existing.Split('\n').ToList();
                int firstNonEmpty = lines.FindIndex(l => !string.IsNullOrWhiteSpace(l));
                if (firstNonEmpty >= 0 && lines[firstNonEmpty].Trim().EndsWith(bioText, StringComparison.Ordinal))
                {
                    return;
                }
                string prefix = date.Year + "年" + date.Month + "月：";
                bool changed = false;
                for (int i = 0; i < lines.Count; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0) continue;
                    if (!line.StartsWith(prefix, StringComparison.Ordinal)) break;
                    string body = line.Substring(prefix.Length);
                    if ((body.StartsWith("受", StringComparison.Ordinal) && body.Contains("委任，出任"))
                        || body.Contains("任命为县令"))
                    {
                        lines.RemoveAt(i);
                        i--;
                        changed = true;
                    }
                }
                if (changed)
                {
                    p.PersonBiography.InGame = string.Join("\n", lines);
                }
            }

            this.addPersonInGameBiography(p, date, bioText);
        }

        public void addZhaoXianEntry(GameDate date, Person p, Person leader)
        {
            this.addTableEntry(date, composeFactionList(p.BelongedFaction),
                String.Format(yearTableStrings["zhaoXian"], p.Name, p.BelongedArchitecture.Name, leader.Name), false);
            this.addPersonInGameBiography(p, date,
                String.Format(yearTableStrings["zhaoXian_p"], p.Name, p.BelongedArchitecture.Name, leader.Name));
            // this.addPersonInGameBiography(leader, date,
            // String.Format(yearTableStrings["dengYong_q"], p.Name, p.BelongedArchitecture.Name, leader.Name));
        }


        public void addOutOfPrincessEntry(GameDate date, Person p, Faction capturer)
        {
            string capturerFaction = capturer == null ? "贼军" : capturer.Name + "军";
            string capturerLeader = capturer?.Leader?.Name ?? "贼军";
            this.addPersonInGameBiography(p, date,
                FormatTemplate("outOfPrincess_p", "所在城池{1}为{2}攻陷，离宫。", p.Name, p.BelongedArchitecture?.Name ?? "", capturerFaction, capturerLeader));
        }

        public void addOutOfPrincessByLeaderDeathEntry(GameDate date, Person p, Faction capturer)
        {
            string capturerFaction = capturer == null ? "贼军" : capturer.Name;
            string capturerLeader = capturer?.Leader?.Name ?? "贼军";
            this.addTableEntry(date, composeFactionList(p.BelongedFaction, capturer),
                FormatTemplate("outOfPrincessByLeaderDeath", "{0}的君主逝世了，新的君主{3}令她不再是妃子。", p.Name, p.BelongedArchitecture?.Name ?? "", capturerFaction, capturerLeader), false);
            this.addPersonInGameBiography(p, date,
                FormatTemplate("outOfPrincessByLeaderDeath_p", "原君辞世，新主{3}遣散后宫，离宫。", p.Name, p.BelongedArchitecture?.Name ?? "", capturerFaction, capturerLeader));
        }

        public void addChangeFactionPrincessEntry(GameDate date, Person p, Faction capturer)
        {
            string capturerFaction = capturer == null ? "贼军" : capturer.Name + "军";
            string capturerLeader = capturer?.Leader?.Name ?? "贼军";
            this.addTableEntry(date, composeFactionList(p.BelongedFaction, capturer),
                FormatTemplate("changeFactionPrincess", "{0}所在的城池{1}被{2}所攻陷，成为{3}的妃子了。", p.Name, p.BelongedArchitecture?.Name ?? "", capturerFaction, capturerLeader), false);
            this.addPersonInGameBiography(p, date,
                FormatTemplate("changeFactionPrincess_p", "所在城池{1}为{2}攻陷，改入{3}后宫。", p.Name, p.BelongedArchitecture?.Name ?? "", capturerFaction, capturerLeader));
            if (capturer?.Leader != null)
            {
                this.addPersonInGameBiography(capturer.Leader, date,
                    FormatTemplate("changeFactionPrincess_q", "任{2}军君主时，麾下克{1}，纳{0}为妃。", p.Name, p.BelongedArchitecture?.Name ?? "", capturer.Name, capturerLeader));
            }
        }

        public void addBecomeNoFactionEntry(GameDate date, Person p, Faction f)
        {
            this.addPersonInGameBiography(p, date,
                String.Format(yearTableStrings["becomeNoFaction_p"], f.Name));
        }

        public void addBecomeNoFactionDueToDestructionEntry(GameDate date, Person p, Faction f)
        {
            this.addPersonInGameBiography(p, date,
                String.Format(yearTableStrings["becomeNoFactionDueToDestruction_p"], f.Name));
        }

        public void addJoinFactionEntry(GameDate date, Person p, Person convincer, Faction f)
        {
            this.addPersonInGameBiography(p, date,
                String.Format(yearTableStrings["joinFaction_p"], convincer.Name, f.Name));
        }

        public void addChangeFactionEntry(GameDate date, Person p, Person convincer, Faction oldFaction, Faction newFaction)
        {
            this.addPersonInGameBiography(p, date,
                String.Format(yearTableStrings["changeFaction_p"], convincer.Name, oldFaction.Name, newFaction.Name));
        }

        public void addObtainedTitleEntry(GameDate date, Person p, PersonDetail.Title title)
        {
            addPersonInGameBiography(p, date, string.Format(yearTableStrings["obtainTitle_p"], title.Name));
        }

        public void addLearnedSkillEntry(GameDate date, Person p, IReadOnlyList<string> skillNames)
        {
            if (p == null || skillNames == null || skillNames.Count == 0) return;
            string fmt = (yearTableStrings != null && yearTableStrings.TryGetValue("learnSkill_p", out var s))
                ? s
                : "习得了技能「{0}」。";
            addPersonInGameBiography(p, date, string.Format(fmt, string.Join("、", skillNames)));
        }

        public void addLearnedStuntEntry(GameDate date, Person p, IReadOnlyList<string> stuntNames)
        {
            if (p == null || stuntNames == null || stuntNames.Count == 0) return;
            string fmt = (yearTableStrings != null && yearTableStrings.TryGetValue("learnStunt_p", out var s))
                ? s
                : "习得了特技「{0}」。";
            addPersonInGameBiography(p, date, string.Format(fmt, string.Join("、", stuntNames)));
        }

        public void addAwardTitleEntry(GameDate date, Person p, PersonDetail.Title title)
        {
            if (p == null || title == null) return;
            this.addPersonInGameBiography(p, date,
                FormatTemplate("awardTitle_p", "获封「{0}」。", title.Name));
        }

        public void addAwardTreasureEntry(GameDate date, Person p, Person leader, Treasure treasure)
        {
            if (p == null || leader == null || treasure == null) return;
            this.addPersonInGameBiography(p, date,
                FormatTemplate("awardTreasure_p", "获{0}赐宝「{1}」。", leader.Name, treasure.Name));
        }

        private static (string WinnerOutcome, string LoserOutcome) FormatChallengeOutcomes(string loserState)
        {
            return loserState switch
            {
                "被打下马" or "被打下馬" => ("将其击落马下", "落马而退"),
                "被击杀" or "被擊殺" => ("将其斩杀", "力竭阵亡"),
                "被俘虏" or "被俘虜" => ("将其生擒", "力屈被俘"),
                "逃跑" => ("迫其败走", "不敌败走"),
                "被救回" => ("敌援将其救走", "幸得援将救回"),
                "被说服" => ("将其说降", "遂即归降"),
                _ => ("对方" + loserState, loserState)
            };
        }

        public void addChallengeEntry(GameDate date, Person winner, Person loser, String loserState)
        {
            if (winner == null || loser == null) return;
            // 过滤与无名盗贼的日常单挑，避免刷屏稀释人物列传
            if (winner.Identity() == 0 || loser.Identity() == 0) return;
            var (winnerOutcome, loserOutcome) = FormatChallengeOutcomes(loserState);
            this.addPersonInGameBiography(winner, date, FormatTemplate("challengeWin_p", "阵前单挑胜{1}，{2}。", winner.Name, loser.Name, winnerOutcome));
            this.addPersonInGameBiography(loser, date, FormatTemplate("challengeLose_p", "阵前单挑败于{0}，{2}。", winner.Name, loser.Name, loserOutcome));
        }

        public void addChallengeDrawEntry(GameDate date, Person p, Person q)
        {
            if (p == null || q == null || p.Identity() == 0 || q.Identity() == 0) return;
            this.addPersonInGameBiography(p, date, FormatTemplate("challengeDraw_p", "与{1}阵前单挑，难分胜负。", p.Name, q.Name));
            this.addPersonInGameBiography(q, date, FormatTemplate("challengeDraw_q", "与{0}阵前单挑，难分胜负。", p.Name, q.Name));
        }

        public void addChallengeDrawKilledEntry(GameDate date, Person p, Person killed)
        {
            if (p == null || killed == null || p.Identity() == 0 || killed.Identity() == 0) return;
            this.addPersonInGameBiography(p, date, FormatTemplate("challengeDrawKilled_p", "与{1}阵前恶战，将其斩杀。", p.Name, killed.Name));
            this.addPersonInGameBiography(killed, date, FormatTemplate("challengeDrawKilled_q", "与{0}阵前恶战，力竭阵亡。", p.Name, killed.Name));
        }

        public void addChallengeDrawBothKilledEntry(GameDate date, Person p, Person q)
        {
            if (p == null || q == null || p.Identity() == 0 || q.Identity() == 0) return;
            this.addPersonInGameBiography(p, date, FormatTemplate("challengeDrawBothKilled_p", "与{1}阵前死斗，同归于尽。", p.Name, q.Name));
            this.addPersonInGameBiography(q, date, FormatTemplate("challengeDrawBothKilled_q", "与{0}阵前死斗，同归于尽。", p.Name, q.Name));
        }
        /*
        public void addBattleEntry(bool addYearTable, GameDate date, OngoingBattle ob, Person p, ArchitectureList architectures,
            Dictionary<Faction, int> factionDamages)
        {
            
            if (factionDamages.Count < 1) return;

            if (p.BelongedFaction == null) return;

            String allFactionStrings = "";
            FactionList fl = new FactionList();
            foreach (Faction f in factionDamages.Keys)
            {
                allFactionStrings += "、" + (f == null ? "贼军" : f.Name);
                fl.Add(f);
            }
            allFactionStrings = allFactionStrings.Substring(1);

            String architectureStrings = "";
            if (architectures.Count > 0)
            {
                foreach (Architecture a in architectures)
                {
                    architectureStrings += "、" + a.Name;
                }
                architectureStrings = architectureStrings.Substring(1);
            }

            int dayDiff = (date.Year - ob.StartYear) * 360 + (date.Month - ob.StartMonth) * 30 + (date.Day - ob.StartDay) - 5;

            Dictionary<Faction, int> totalDamages = new Dictionary<Faction, int>();
            foreach (Faction f in factionDamages.Keys)
            {
                totalDamages.Add(f, 0);
                foreach (KeyValuePair<Faction, int> pair in factionDamages)
                {
                    if (f != pair.Key)
                    {
                        totalDamages[f] += pair.Value;
                    }
                }
            }

            List<KeyValuePair<Faction, int>> damageList = totalDamages.ToList();
            damageList.Sort((firstPair, nextPair) => -firstPair.Value.CompareTo(nextPair.Value));

            List<KeyValuePair<Faction, int>> selfDamageList = factionDamages.ToList();
            selfDamageList.Sort((firstPair, nextPair) => firstPair.Value.CompareTo(nextPair.Value));

            String victorDescription = "";
            String selfDescription = "";

            if (ob.Skirmish)
            {
                if (damageList.Count > 1)
                {
                    if (damageList[0].Value > damageList[1].Value * 1.5)
                    {
                        victorDescription = (damageList[0].Key == null ? "贼军" : damageList[0].Key.Name) + "大胜";
                    }
                    else if (damageList[0].Value > damageList[1].Value * 1.2)
                    {
                        victorDescription = (damageList[0].Key == null ? "贼军" : damageList[0].Key.Name) + "小胜";
                    }
                    else
                    {
                        victorDescription = "互有胜负";
                    }

                    int rank = 0;
                    foreach (KeyValuePair<Faction, int> i in damageList)
                    {
                        if (i.Key == p.BelongedFaction)
                        {
                            if (rank == 0)
                            {
                                if (damageList[0].Value > damageList[1].Value * 1.5)
                                {
                                    selfDescription = "并大胜敌人";
                                }
                                else if (damageList[0].Value > damageList[1].Value * 1.2)
                                {
                                    selfDescription = "并小胜敌人";
                                }
                                else
                                {
                                    selfDescription = "互有胜负";
                                }
                            }
                            else if (rank == damageList.Count - 1)
                            {
                                if (damageList[0].Value > damageList[rank].Value * 1.5)
                                {
                                    selfDescription = "却遭到大败";
                                }
                                else if (damageList[0].Value > damageList[rank].Value * 1.2)
                                {
                                    selfDescription = "却遭遇小败";
                                }
                                else
                                {
                                    selfDescription = "互有胜负";
                                }
                            }
                        }
                        rank++;
                    }
                }
            }

            if (ob.Skirmish)
            {
                if (addYearTable)
                {
                    this.addTableEntry(date, fl, String.Format(yearTableStrings["battleSkirmish"],
                        p.BelongedFaction == null ? "贼军" : p.BelongedFaction.Name,
                        allFactionStrings + "之间",
                        "",
                        architectureStrings,
                        "",
                        "",
                        dayDiff  * Session.Parameters.DayInTurn + "天",
                        victorDescription), false);
                }
                this.addPersonInGameBiography(p, date, String.Format(yearTableStrings["battleSkirmish_p"],
                    p.BelongedFaction == null ? "贼军" : p.BelongedFaction.Name,
                    allFactionStrings + "之间",
                    "",
                    architectureStrings,
                    "",
                    "",
                    dayDiff  * Session.Parameters.DayInTurn + "天",
                    selfDescription));
            }
            else
            {
                foreach (Architecture a in architectures)
                {
                    if (a.BelongedFaction == null
                        || (a.OldFactionName != a.BelongedFaction.Name))
                    {
                        if (addYearTable)
                        {
                            this.addTableEntry(date, fl, String.Format(yearTableStrings["battleOccupy"],
                                p.BelongedFaction == null ? "贼军" : p.BelongedFaction.Name,
                                allFactionStrings + "之间",
                                a.BelongedFaction == null ? "贼军" : a.BelongedFaction.Name,
                                a.Name,
                                a.BelongedFaction == null ? "贼军" : a.BelongedFaction.Name,
                                a.OldFactionName,
                                dayDiff  * Session.Parameters.DayInTurn + "天"), false);
                        }

                        if (p.BelongedFaction == a.BelongedFaction)
                        {
                            this.addPersonInGameBiography(p, date, String.Format(yearTableStrings["battleOccupy_p"],
                                    p.BelongedFaction == null ? "贼军" : p.BelongedFaction.Name,
                                    allFactionStrings + "之间",
                                    a.BelongedFaction == null ? "贼军" : a.BelongedFaction.Name,
                                    a.Name,
                                    a.BelongedFaction == null ? "贼军" : a.BelongedFaction.Name,
                                    a.OldFactionName,
                                    dayDiff * Session.Parameters.DayInTurn + "天"));
                        }
                        else if (p.BelongedFaction.Name == a.OldFactionName)
                        {
                            this.addPersonInGameBiography(p, date, String.Format(yearTableStrings["battleOccupy_q"],
                                    p.BelongedFaction == null ? "贼军" : p.BelongedFaction.Name,
                                    allFactionStrings + "之间",
                                    a.BelongedFaction == null ? "贼军" : a.BelongedFaction.Name,
                                    a.Name,
                                    a.BelongedFaction == null ? "贼军" : a.BelongedFaction.Name,
                                    a.OldFactionName,
                                    dayDiff * Session.Parameters.DayInTurn + "天"));
                        }
                        else
                        {
                            this.addPersonInGameBiography(p, date, String.Format(yearTableStrings["battleOccupy_r"],
                                    p.BelongedFaction == null ? "贼军" : p.BelongedFaction.Name,
                                    allFactionStrings + "之间",
                                    a.BelongedFaction == null ? "贼军" : a.BelongedFaction.Name,
                                    a.Name,
                                    a.BelongedFaction == null ? "贼军" : a.BelongedFaction.Name,
                                    a.OldFactionName,
                                    dayDiff * Session.Parameters.DayInTurn + "天"));
                        }
                    }
                    else
                    {
                        String offenderString = "";

                        if (fl.Count > 1)
                        {
                            foreach (Faction f in fl)
                            {
                                if (f != a.BelongedFaction)
                                {
                                    offenderString += "、" + f.Name;
                                }
                            }
                            offenderString = offenderString.Substring(1);
                        }

                        if (addYearTable)
                        {
                            this.addTableEntry(date, fl, String.Format(yearTableStrings["battleRetreat"],
                                p.BelongedFaction == null ? "贼军" : p.BelongedFaction.Name,
                                allFactionStrings + "之间",
                                a.BelongedFaction == null ? "贼军" : a.BelongedFaction.Name,
                                a.Name,
                                offenderString,
                                a.OldFactionName,
                                dayDiff * Session.Parameters.DayInTurn + "天"), false);
                        }

                        if (a.BelongedFaction == p.BelongedFaction)
                        {
                            this.addPersonInGameBiography(p, date, String.Format(yearTableStrings["battleRetreat_p"],
                                p.BelongedFaction == null ? "贼军" : p.BelongedFaction.Name,
                                allFactionStrings + "之间",
                                a.BelongedFaction == null ? "贼军" : a.BelongedFaction.Name,
                                a.Name,
                                offenderString,
                                a.OldFactionName,
                                dayDiff * Session.Parameters.DayInTurn + "天"));
                        }
                        else
                        {
                            this.addPersonInGameBiography(p, date, String.Format(yearTableStrings["battleRetreat_q"],
                                p.BelongedFaction == null ? "贼军" : p.BelongedFaction.Name,
                                allFactionStrings + "之间",
                                a.BelongedFaction == null ? "贼军" : a.BelongedFaction.Name,
                                a.Name,
                                offenderString,
                                a.OldFactionName,
                                dayDiff * Session.Parameters.DayInTurn + "天"));
                        }
                    }
                }
            } 
            

        }

    }
    */
    }
}
