using TMPro;
using UI.Result;
using UI.Settings;
using UnityEngine;

namespace UI.InGame
{
    public class ScoreIndicator : MonoBehaviour
    {
        private static ScoreIndicator _instance;
        public TextMeshProUGUI scoreText;
        public TextMeshProUGUI titleText;
        
        private AchievementType _achievementType;

        private int _settingsIndex;
        private bool _autoPlay;
        
        public static ScoreIndicator Instance =>
            _instance ??= FindAnyObjectByType<ScoreIndicator>(FindObjectsInactive.Include);

        private void Start()
        {
            _instance = this;
            _achievementType = (AchievementType)SettingsPool.GetValue("achievement_type");

            UpdateText();
        }

        private void OnEnable()
        {
            _settingsIndex = SettingsPool.GetValue("score_indicator_content");
            _autoPlay = SettingsPool.GetValue("auto_play") == 1;
        }

        public void UpdateText()
        {
            if (_autoPlay)
            {
                titleText.text = _settingsIndex switch
                {
                    0 => "",
                    _ => "AUTOPLAY"
                };
            }
            else
            {
                titleText.text = _settingsIndex switch
                {
                    0 => "",
                    1 => "COMBO",
                    2 => "ACHIEVEMENT",
                    3 => "ACHIEVEMENT",
                    4 => "SCORE",
                    5 => "SCORE",
                    _ => ""
                };
            }

            scoreText.text = _settingsIndex switch
            {
                0 => "",
                1 => Scoreboard.Combo.ToString(),

                2 => GetAchievementRichText(Scoreboard.GetCurrentAchievement(_achievementType)
                    .ToString(_achievementType == AchievementType.Finale ? "0.00" : "0.0000") + "%"),
                3 => GetAchievementRichText((Scoreboard.GetDeltaAchievement(_achievementType) + 100).ToString(
                    _achievementType == AchievementType.Finale ? "0.00" : "0.0000") + "%"),
                4 => Scoreboard.GetScore().ToString(),
                5 => (Scoreboard.GetDeltaScore(AchievementType.Finale).deltaBasicScore +
                    Scoreboard.GetTotalScore() - Scoreboard.GetHighestExtraScore()).ToString(),
                _ => ""
            };

            if (_settingsIndex == 1 && Scoreboard.Combo < 2)
            {
                titleText.text = "";
                scoreText.text = "";
            }

            return;

            string GetAchievementRichText(string scoreString)
            {
                var splitResult = scoreString.Split(".");

                return splitResult[0] + $"<size=80%>.{splitResult[1]}</size>";
            }
        }
    }
}