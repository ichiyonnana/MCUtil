// MCUColliderHelperEditor.cs
using UnityEditor;
using UnityEngine;
using MagicaCloth;

/// <summary>
/// MagicaCapsuleCollider を操作するためのエディタ拡張
/// </summary>
[CustomEditor(typeof(MCUColliderHelper))]
public class MCUColliderHelperEditor : Editor
{
    private float length = 0.5f;
    private float startRadius = 0.1f;
    private float endRadius = 0.1f;
    private Vector3 colliderPosition; // コライダー位置

    private int fixedPositionIndex; // ラジオボタンのインデックス

    private MagicaCapsuleCollider capsuleCollider; // 子のコライダー

    private const string FixedPositionKey = "MCUColliderHelper_FixedPosition";

    private bool isRadiusLinked = false; // スフィア半径の連動

    /// <summary>
    /// インスペクターの初期化
    /// </summary>
    private void OnEnable()
    {
        // MCUColliderHelper にアタッチされたオブジェクトを取得
        MCUColliderHelper helper = (MCUColliderHelper)target;

        // MCUColliderHelper の子オブジェクトにある MagicaCapsuleCollider を取得
        capsuleCollider = helper.GetComponentInChildren<MagicaCapsuleCollider>();

        if (capsuleCollider != null)
        {
            // 子コライダーが見つかれば、そのプロパティを UI に反映
            length = capsuleCollider.Length;
            startRadius = capsuleCollider.StartRadius;
            endRadius = capsuleCollider.EndRadius;

            // コライダーの位置をローカル座標で取得
            colliderPosition = capsuleCollider.transform.localPosition;
        }

        // EditorPrefs からラジオボタンの選択を取得
        fixedPositionIndex = EditorPrefs.GetInt(FixedPositionKey, 1); // 初期値は 1
    }

    /// <summary>
    /// インスペクターの描画
    /// </summary>
    public override void OnInspectorGUI()
    {
        // UI の表示
        GUILayout.Label("Collider Settings", EditorStyles.boldLabel);

        // 変更の監視
        EditorGUI.BeginChangeCheck();

        // Length スライダー
        length = EditorGUILayout.Slider("Length", length, 0.0f, 1.0f);

        // Start Radius スライダー
        startRadius = EditorGUILayout.Slider("Start Radius", startRadius, 0.0f, 1.0f);

        // End Radius スライダー
        endRadius = EditorGUILayout.Slider("End Radius", endRadius, 0.0f, 1.0f);

        // 値に変更があった場合は子コライダーに反映
        if (EditorGUI.EndChangeCheck())
        {
            UpdateColliderSettings();
        }

        // スフィア半径の連動
        isRadiusLinked = GUILayout.Toggle(isRadiusLinked, "Link Sphere Radius");
        UpdateRadiusLinking();

        // FixedPosition のラジオボタン
        GUILayout.Label("Fixed Position", EditorStyles.boldLabel);
        fixedPositionIndex = GUILayout.SelectionGrid(fixedPositionIndex, new[] { "StartSphereOuter", "StartSphereCenter", "CapsuleCenter", "EndSphereCenter", "EndSphereOuter" }, 1);

        // EditorPrefs にラジオボタンの選択を保存
        EditorPrefs.SetInt(FixedPositionKey, fixedPositionIndex);


        GUILayout.Label("Func", EditorStyles.boldLabel);
        if (GUILayout.Button("Reset Start Pos")){RestStartPosition();}

        // インスペクターを再描画
        Repaint();
    }
    
    /// <summary>
    /// UI 操作をコライダーに反映するメソッド
    /// </summary>
    private void UpdateColliderSettings()
    {
        if (capsuleCollider != null)
        {
            // 現在の位置
            Vector3 currentPosition = capsuleCollider.transform.localPosition;

            // Length 増分
            float lengthChange = length - capsuleCollider.Length;
            // StartRadius 増分
            float startRadiusChange = startRadius - capsuleCollider.StartRadius;
            // EndRadius 増分
            float endRadiusChange = endRadius - capsuleCollider.EndRadius;

            // Length 変更時に基準点の絶対位置が動かないように位置調整
            if (lengthChange != 0)
            {
                // StartSphereOuter, StartSphereCenter の場合、X に増分を加算
                if (fixedPositionIndex == 0 || fixedPositionIndex == 1) 
                {
                    capsuleCollider.transform.localPosition = currentPosition + new Vector3(lengthChange, 0f, 0f);
                }
                // EndSphereOuter, EndSphereCenter の場合、X から増分を減算
                else if (fixedPositionIndex == 3 || fixedPositionIndex == 4) 
                {
                    capsuleCollider.transform.localPosition = currentPosition - new Vector3(lengthChange, 0f, 0f);
                }
            }

            // StartSphereOuter の場合、StartRadius の変更に応じて位置をと length を調整
            if (startRadiusChange != 0)
            {
                if (fixedPositionIndex == 0)
                {
                    capsuleCollider.transform.localPosition += new Vector3(startRadiusChange, 0f, 0f);
                    length -= startRadiusChange / 2f;
                    capsuleCollider.transform.localPosition = currentPosition + new Vector3(startRadiusChange / 2f, 0f, 0f);
                }

            }

            // StartSphereOuter の場合、StartRadius の変更に応じて位置をと length を調整
            if (endRadiusChange != 0)
            {
                if (fixedPositionIndex == 4)
                {
                    capsuleCollider.transform.localPosition -= new Vector3(endRadiusChange, 0f, 0f);
                    length -= endRadiusChange / 2f;
                    capsuleCollider.transform.localPosition = currentPosition - new Vector3(endRadiusChange / 2f, 0f, 0f);
                }
            }

            // ヘルパーの UI の値を子コライダーのパラメータに反映
            capsuleCollider.Length = length;
            capsuleCollider.StartRadius = startRadius;
            capsuleCollider.EndRadius = endRadius;

            // コライダーの プレビューが更新されないので 3D ビューを強制的に更新
            SceneView.RepaintAll();

        }
    }

    /// <summary>
    /// スフィア半径の連動を更新するメソッド
    /// </summary>
    private void UpdateRadiusLinking()
    {
        if (capsuleCollider != null && isRadiusLinked)
        {
            endRadius = startRadius;
            capsuleCollider.StartRadius = startRadius;
            capsuleCollider.EndRadius = startRadius;
        }
    }

    /// <summary>
    /// コライダーを中心に移動させるメソッド
    /// </summary>
    private void RestStartPosition()
    {
        MCUColliderHelper helper = (MCUColliderHelper)target;

        // コンポーネントからアタッチ先の GameObject を取得
        GameObject gameObject = helper.gameObject;

        // コンポーネントがアタッチされているオブジェクトのpositionXを0にする
        if (gameObject != null)
        {
            Vector3 currentPosition;
            currentPosition = gameObject.transform.localPosition;
            currentPosition.x = 0f;
            gameObject.transform.localPosition = currentPosition;

            currentPosition = capsuleCollider.transform.localPosition;
            currentPosition.x = capsuleCollider.Length;
            capsuleCollider.transform.localPosition = currentPosition;
        }
    }
}