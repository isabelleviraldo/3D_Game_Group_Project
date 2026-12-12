using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/*
 * FISH AND SHIPS - LEVEL TOOLS (Brandon)
 * Menu: Tools > Fish and Ships > ...
 *
 * "Make Deck Bigger (25%)" spreads the open scene out:
 *   - the wooden deck under "Floor" gets 25% wider/longer
 *   - every station, counter, crate, customer, spawner, fishing spot... moves
 *     outward from the middle by 25% (so there's more room between them)
 *   - the Main Camera pulls back 25% so everything still fits
 * Ctrl/Cmd+Z undoes it. Click it again to grow more.
 */
public static class LevelTools
{
    const float Factor = 1.25f;

    // Things that should NOT be moved
    static readonly string[] Skip =
    {
        "Main Camera", "Directional Light", "EventSystem", "Canvas", "Floor",
        "RoundManager", "FoodModels", "ShipLanterns", "Ocean"
    };

    [MenuItem("Tools/Fish and Ships/Make Deck Bigger (25%)")]
    static void MakeDeckBigger()
    {
        Scene scene = SceneManager.GetActiveScene();
        int moved = 0;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            string n = root.name;

            if (n == "Floor")
            {
                // Grow the wooden deck (child of Floor), not the big gray plane
                foreach (Transform child in root.transform)
                {
                    Undo.RecordObject(child, "Make Deck Bigger");
                    Vector3 s = child.localScale;
                    child.localScale = new Vector3(s.x * Factor, s.y, s.z * Factor);
                }
                continue;
            }

            if (n == "Main Camera")
            {
                Undo.RecordObject(root.transform, "Make Deck Bigger");
                root.transform.position *= Factor; // pull back + up
                continue;
            }

            if (System.Array.IndexOf(Skip, n) >= 0) continue;

            // Hidden ingredient templates parked far away: leave them alone
            Vector3 p = root.transform.position;
            if (Mathf.Abs(p.x) > 25f || Mathf.Abs(p.z) > 25f) continue;

            Undo.RecordObject(root.transform, "Make Deck Bigger");
            root.transform.position = new Vector3(p.x * Factor, p.y, p.z * Factor);
            moved++;
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Make Deck Bigger: deck +25%, moved " + moved + " objects outward, camera pulled back. Cmd+Z to undo.");
    }
}
