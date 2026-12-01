using UnityEngine;

public class SaveManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;


    private const string TotalCoinKey = "TotalCoin";
    private const string TotalIlyaCoinKey = "TotalIlyaCoin";
    private const string TotalGemKey = "TotalGem";
    private const string TotalDotCoinKey = "TotalDotCoin";
    private const string HighScoreKey = "HighScore";


    private void OnEnable()
    {
        GameEvents.GameOver += SaveTotalCoin;
        GameEvents.GameOver += SaveHighScore;
    }


    private void OnDisable()
    {
        GameEvents.GameOver -= SaveTotalCoin;
        GameEvents.GameOver -= SaveHighScore;
    }


    private void SaveTotalCoin()
    {
        int currentCoin =
            gameManager.Score;

        int totalCoin =
            GetTotalCoin() + currentCoin;
        
        PlayerPrefs.SetInt(
            TotalCoinKey,
            totalCoin
        );

        PlayerPrefs.SetInt(TotalIlyaCoinKey, GetTotalIlyaCoins() + gameManager.IlyaCoins);
        PlayerPrefs.SetInt(TotalGemKey, GetTotalGems() + gameManager.Gems);
        PlayerPrefs.SetInt(TotalDotCoinKey, GetTotalDotCoins() + gameManager.DotCoins);

        PlayerPrefs.Save();
    }

    private void SaveHighScore()
    {
        float currentScore =
            gameManager.Distance;

        float highestScore =
            GetHighestScore();
        
        if (currentScore < highestScore)
            return;
        
        PlayerPrefs.SetFloat(
            HighScoreKey,
            currentScore
        );

        PlayerPrefs.Save();
    }


    public int GetTotalCoin()
    {
        return PlayerPrefs.GetInt(
            TotalCoinKey,
            0
        );
    }

    public int GetTotalIlyaCoins() => PlayerPrefs.GetInt(TotalIlyaCoinKey, 0);
    public int GetTotalGems() => PlayerPrefs.GetInt(TotalGemKey, 0);
    public int GetTotalDotCoins() => PlayerPrefs.GetInt(TotalDotCoinKey, 0);

    public int GetTotalCollectible(CollectibleType type) => type switch
    {
        CollectibleType.IlyaCoin => GetTotalIlyaCoins(),
        CollectibleType.Gem => GetTotalGems(),
        _ => GetTotalDotCoins()
    };

    public float GetHighestScore()
    {
        return PlayerPrefs.GetFloat(
            HighScoreKey,
            0
        );
    }
}