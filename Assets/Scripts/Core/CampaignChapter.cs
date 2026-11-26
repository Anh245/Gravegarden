using UnityEngine;

public sealed class CampaignChapter : MonoBehaviour
{
    public const string Ashen = "AshenNecropolis";
    public const string Mist = "MistCrypts";
    [SerializeField] private bool mist;
    [SerializeField] private SpriteRenderer ground;
    [SerializeField] private EnemyRoute firstRoute;
    [SerializeField] private EnemyRoute secondRoute;

    public string ActLabel(int wave)
    {
        if (wave <= 2) return mist ? "Hồi I · Qua cầu" : "Hồi I · Hai ngả vào mộ";
        if (wave <= 4) return mist ? "Hồi II · Chia tuyến" : "Hồi II · Vây điểm giao";
        return mist ? "Hồi III · Chuông gọi hồn" : "Hồi III · Quan tài thức giấc";
    }

    public static string NextScene(string scene) => scene == "Garden" ? Ashen : scene == Ashen ? Mist : null;
    public static string Scenario(string scene) => scene == Ashen ? "ashen_v1" : scene == Mist ? "mist_v1" : "garden_v1";

    public static bool IsUnlocked(string scene) => PlayerPrefs.GetInt("gravegarden.chapter." + scene, 0) == 1;
    public static void Unlock(string scene)
    {
        if (string.IsNullOrEmpty(scene)) return;
        PlayerPrefs.SetInt("gravegarden.chapter." + scene, 1);
        PlayerPrefs.Save();
    }

    public void PrepareMap(BuildGrid grid)
    {
        Bounds bounds = ground.bounds;
        var upper = firstRoute.CopyPoints();
        var lower = secondRoute.CopyPoints();
        grid.transform.position = new Vector3(bounds.min.x, bounds.min.y, grid.transform.position.z);
        grid.CreateChapterCells(bounds, upper, lower, mist);
    }

}
