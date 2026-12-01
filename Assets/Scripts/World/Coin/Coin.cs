using UnityEngine;

public enum CollectibleType
{
    DotCoin = 0,
    IlyaCoin = 1,
    Gem = 2
}

public class Coin : MonoBehaviour
{
    [SerializeField] private CollectibleType collectibleType = CollectibleType.DotCoin;
    [SerializeField] private int scoreValue = 1;

    private GameManager gameManager;

    public CollectibleType Type => collectibleType;
    public int ScoreValue => scoreValue;

    private void Awake()
    {
        gameManager = FindFirstObjectByType<GameManager>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") && !other.transform.root.CompareTag("Player"))
            return;

        Collect();
    }

    private void Collect()
    {
        if (gameManager == null)
            gameManager = FindFirstObjectByType<GameManager>();

        if (gameManager != null)
            gameManager.AddCollectible(collectibleType, scoreValue);

        gameObject.SetActive(false);
    }
}
