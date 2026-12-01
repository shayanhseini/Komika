using UnityEngine;

public class ChunkDifficultyPatternController : MonoBehaviour
{
    [SerializeField] private GameObject[] easyPatterns;
    [SerializeField] private GameObject[] mediumPatterns;
    [SerializeField] private GameObject[] hardPatterns;

    public void Configure(DifficultyManager difficultyManager, bool generateContent)
    {
        SetAllInactive(easyPatterns);
        SetAllInactive(mediumPatterns);
        SetAllInactive(hardPatterns);

        int tier = difficultyManager != null ? difficultyManager.Tier : 0;
        GameObject[] candidates;
        if (!generateContent || tier == 0)
            candidates = easyPatterns;
        else if (tier == 1)
            candidates = Random.value < 0.25f ? easyPatterns : mediumPatterns;
        else
            candidates = Random.value < 0.25f ? mediumPatterns : hardPatterns;

        if (candidates == null || candidates.Length == 0) return;
        GameObject selected = !generateContent
            ? PickPatternWithFrontCollectibles(candidates)
            : candidates[Random.Range(0, candidates.Length)];
        if (selected != null) selected.SetActive(true);
    }

    private static GameObject PickPatternWithFrontCollectibles(GameObject[] patterns)
    {
        for (int i = 0; i < patterns.Length; i++)
        {
            GameObject p = patterns[i];
            if (p == null) continue;
            Coin[] coins = p.GetComponentsInChildren<Coin>(true);
            for (int c = 0; c < coins.Length; c++)
            {
                if (coins[c] != null && coins[c].transform.localPosition.y <= 0.5f && coins[c].transform.position.z >= 6f)
                    return p;
            }
        }
        return patterns[Random.Range(0, patterns.Length)];
    }

    private static void SetAllInactive(GameObject[] patterns)
    {
        if (patterns == null) return;
        foreach (GameObject pattern in patterns)
            if (pattern != null) pattern.SetActive(false);
    }
}
