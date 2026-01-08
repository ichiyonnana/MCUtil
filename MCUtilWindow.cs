using UnityEditor;
using UnityEngine;
using MagicaCloth;

// 定数をまとめたクラス（プレフィックスをこちらに移動）
internal static class MCUtilConstants
{
    public const string EmptyPrefix = "_MCUE_";
    public const string CapsulePrefix = "MCUC_";
    public const string SpherePrefix = "MCUS_";
}

// <summary>
// MagicaCapsuleCollider を操作するためのエディタ拡張
public class MCUtilWindow : EditorWindow
{
    [MenuItem("Tools/MCUtil")]
    public static void ShowWindow()
    {
        GetWindow<MCUtilWindow>("MCUtil");
    }

    private void OnGUI()
    {
        if (GUILayout.Button("Create Capsule Collider"))
        {
            CreateMagicaCapsuleColliders();
        }

        if (GUILayout.Button("Create Sphere Collider"))
        {
            CreateMagicaSphereColliders();
        }

        if (GUILayout.Button("Remove Helper"))
        {
            RemoveHelper();
        }
    }

    // Magica Capsule Collider を作成するメソッド
    private void CreateMagicaCapsuleColliders()
    {
        if (Selection.gameObjects.Length == 0)
        {
            Debug.Log("[MCUtil] No objects selected.");
            return;
        }

        // 全ての選択オブジェクトにコライダ追加
        foreach (GameObject obj in Selection.gameObjects)
        {
            // 生成オブジェクト名
            string colliderName = $"{MCUtilConstants.CapsulePrefix}{obj.name}";
            string emptyName = $"{MCUtilConstants.EmptyPrefix}{obj.name}";

            // 最も遠い子の取得
            Transform farthestChild;
            float distance = GetFarthestChildDistance(obj.transform, out farthestChild);

            // ヘルパー用に空の GameObject を作成し子として配置
            GameObject emptyObject = new GameObject(emptyName);
            emptyObject.transform.SetParent(obj.transform, false);

            // 同位置でない子を持っていればその方向に X+ を向ける
            if (distance != 0)
            {
                SetEmptyRotation(emptyObject.transform, obj.transform, farthestChild);
            }

            // Magica Capsule Collider を子として追加
            GameObject colliderObj = new GameObject(colliderName);
            colliderObj.transform.SetParent(emptyObject.transform, false);
            var capsule = colliderObj.AddComponent<MagicaCapsuleCollider>();

            // 同位置でない子があれば距離から length を調整し中間点に再配置        
            if (distance != 0)
            {   
                capsule.Length = distance / 2f;
                Vector3 middlePoint = (obj.transform.position + farthestChild.position) / 2f;
                colliderObj.transform.position = middlePoint;
            }

            // ヘルパー用オブジェクトに MCUColliderHelper コンポーネントを追加
            MCUColliderHelper helper = emptyObject.AddComponent<MCUColliderHelper>();
        }
    }

    // Magica Sphere Collider を作成するメソッド
    private void CreateMagicaSphereColliders()
    {
        if (Selection.gameObjects.Length == 0)
        {
            Debug.Log("[MCUtil] No objects selected.");
            return;
        }

        foreach (GameObject obj in Selection.gameObjects)
        {
            string colliderName = $"{MCUtilConstants.SpherePrefix}{obj.name}";

            // Magica Sphere Collider を子として追加
            GameObject colliderObj = new GameObject(colliderName);
            colliderObj.transform.SetParent(obj.transform, false);
            var sphere = colliderObj.AddComponent<MagicaSphereCollider>();
        }
    }

    // ヘルパーオブジェクトを削除するメソッド
    private void RemoveHelper()
    {
        // シーン内のすべてのオブジェクトを取得
        GameObject[] allObjects = GameObject.FindObjectsOfType<GameObject>();

        // EmptyPrefix で始まるオブジェクトを検索し､中身を外に出して自身は消す
        foreach (GameObject obj in allObjects)
        {
            // オブジェクト名が EmptyPrefix で始まる場合に処理を行う
            if (obj.name.StartsWith(MCUtilConstants.EmptyPrefix))
            {
                // EmptyPrefix 配下のすべてのオブジェクトを一段親に移動
                foreach (Transform child in obj.transform)
                {
                    child.SetParent(obj.transform.parent, true);
                }

                // オブジェクトを削除
                DestroyImmediate(obj);
            }
        }
    }

    // 親オブジェクトから最も遠い子オブジェクトと取得し、その距離を返すメソッド
    private float GetFarthestChildDistance(Transform parent, out Transform farthestChild)
    {
        float maxDistance = 0f;
        farthestChild = null;

        foreach (Transform child in parent)
        {
            float distance = Vector3.Distance(parent.position, child.position);
            if (distance > maxDistance)
            {
                maxDistance = distance;
                farthestChild = child;
            }
        }
        return maxDistance;
    }

    // 空の GameObject の回転を設定するメソッド
    private void SetEmptyRotation(Transform emptyTransform, Transform parentTransform, Transform farthestChild)
    {
        // 親と子の位置差ベクトルを求め、親→子方向を X 基底とする
        Vector3 directionToChild = (farthestChild.position - parentTransform.position).normalized;
        Vector3 xBasis = directionToChild;

        // ワールド座標でのY軸とZ軸を取得
        Vector3 worldY = Vector3.up;
        Vector3 worldZ = Vector3.forward;

        // X基底とワールドY軸の内積と、X基底とワールドZ軸の内積を計算
        float dotXY = Vector3.Dot(xBasis, worldY);
        float dotXZ = Vector3.Dot(xBasis, worldZ);

        // 内積を比較し大きい方のベクトルと X 基底との外積で 2 番目の基底を決定する
        Vector3 yBasis, zBasis;

        if (Mathf.Abs(dotXZ) > Mathf.Abs(dotXY))
        {
            // X基底とワールドZとの内積が大きい場合            
            zBasis = Vector3.Cross(xBasis, worldY).normalized; // Z基底はXとYの外積
            yBasis = Vector3.Cross(zBasis, xBasis).normalized; // Y基底はZとXの外積
        }
        else
        {
            // X基底とワールドYとの内積が大きい場合
            yBasis = Vector3.Cross(xBasis, worldZ).normalized; // Y基底はXとZの外積
            zBasis = Vector3.Cross(xBasis, yBasis).normalized; // Z基底はXとYの外積
        }

        // 親位置と新しい基底を元に回転行列を作成
        Matrix4x4 rotationMatrix = new Matrix4x4();
        rotationMatrix.SetColumn(0, xBasis);
        rotationMatrix.SetColumn(1, yBasis);
        rotationMatrix.SetColumn(2, zBasis);
        rotationMatrix.SetColumn(3, new Vector4(parentTransform.position.x, parentTransform.position.y, parentTransform.position.z, 1));

        // 回転のみ適用
        emptyTransform.rotation = rotationMatrix.rotation;
    }
}
