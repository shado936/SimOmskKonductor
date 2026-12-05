using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class SC_FPSCounter : MonoBehaviour
{
    /* Assign this script to any object in the Scene to display frames per second */

    [Header("Display Settings")]
    public float updateInterval = 0.5f; // How often should the number update
    public Vector2 labelPosition = new Vector2(5, 5); // Position on screen (X, Y)
    public Vector2 labelSize = new Vector2(150, 50); // Size of the label area
    public string labelPrefix = "FPS: "; // Prefix text before FPS value
    public string labelSuffix = ""; // Suffix text after FPS value
    public int decimalPlaces = 2; // Number of decimal places to display

    [Header("Style Settings")]
    public Color textColor = Color.white;
    public FontStyle fontStyle = FontStyle.Bold;
    public int fontSize = 20;
    public TextAnchor alignment = TextAnchor.UpperLeft;
    public Color backgroundColor = new Color(0, 0, 0, 0.7f); // Semi-transparent black
    public bool showBackground = true;

    // Private variables
    float accum = 0.0f;
    int frames = 0;
    float timeleft;
    float fps;

    GUIStyle textStyle;
    GUIStyle backgroundStyle;

    void Start()
    {
        InitializeStyles();
        timeleft = updateInterval;
    }

    void InitializeStyles()
    {
        // Text style
        textStyle = new GUIStyle();
        textStyle.fontStyle = fontStyle;
        textStyle.normal.textColor = textColor;
        textStyle.fontSize = fontSize;
        textStyle.alignment = alignment;

        // Background style
        backgroundStyle = new GUIStyle();
        backgroundStyle.normal.background = MakeBackgroundTexture();
    }

    Texture2D MakeBackgroundTexture()
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, backgroundColor);
        texture.Apply();
        return texture;
    }

    void Update()
    {
        timeleft -= Time.deltaTime;

        // Prevent division by zero
        float deltaTime = Time.deltaTime;
        if (deltaTime > 0)
        {
            accum += Time.timeScale / deltaTime;
            ++frames;
        }

        // Interval ended - update GUI text and start new interval
        if (timeleft <= 0.0)
        {
            fps = (accum / frames);
            timeleft = updateInterval;
            accum = 0.0f;
            frames = 0;
        }
    }

    void OnGUI()
    {
        // Update styles in real-time if changed (for editor)
        if (textStyle == null || backgroundStyle == null)
        {
            InitializeStyles();
        }
        else
        {
            // Update style properties in case they changed in inspector
            textStyle.fontStyle = fontStyle;
            textStyle.normal.textColor = textColor;
            textStyle.fontSize = fontSize;
            textStyle.alignment = alignment;
        }

        // Calculate the rectangle for the label
        Rect labelRect = new Rect(labelPosition.x, labelPosition.y, labelSize.x, labelSize.y);

        // Draw background if enabled
        if (showBackground && backgroundStyle != null)
        {
            GUI.Box(labelRect, "", backgroundStyle);
        }

        // Format the FPS string
        string formatString = "F" + Mathf.Clamp(decimalPlaces, 0, 4);
        string fpsText = labelPrefix + fps.ToString(formatString) + labelSuffix;

        // Display the fps
        GUI.Label(labelRect, fpsText, textStyle);
    }

#if UNITY_EDITOR
    // This draws a visual handle in the Scene view to show the label position
    void OnDrawGizmosSelected()
    {
        // Convert screen position to world position for visualization
        Vector2 screenPos = labelPosition;
        Vector3 worldPos = Camera.current ? Camera.current.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 10)) : Vector3.zero;

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(worldPos, new Vector3(labelSize.x / 100f, labelSize.y / 100f, 0));

        // Draw text
#if UNITY_EDITOR
        Handles.Label(worldPos, "FPS Counter Position");
#endif
    }
#endif
}

// Optional: Custom Editor for better inspector experience
#if UNITY_EDITOR
[CustomEditor(typeof(SC_FPSCounter))]
public class SC_FPSCounterEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        SC_FPSCounter script = (SC_FPSCounter)target;

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("The FPS counter will be displayed on the screen at the specified position.\nUse the Scene view gizmo to see the label position.", MessageType.Info);

        if (GUILayout.Button("Reset Position to Top-Left"))
        {
            script.labelPosition = new Vector2(5, 5);
            EditorUtility.SetDirty(script);
        }

        if (GUILayout.Button("Reset Position to Top-Right"))
        {
            script.labelPosition = new Vector2(Screen.width - script.labelSize.x - 5, 5);
            EditorUtility.SetDirty(script);
        }

        if (GUILayout.Button("Reset Position to Bottom-Left"))
        {
            script.labelPosition = new Vector2(5, Screen.height - script.labelSize.y - 5);
            EditorUtility.SetDirty(script);
        }

        if (GUILayout.Button("Reset Position to Bottom-Right"))
        {
            script.labelPosition = new Vector2(Screen.width - script.labelSize.x - 5, Screen.height - script.labelSize.y - 5);
            EditorUtility.SetDirty(script);
        }
    }
}
#endif