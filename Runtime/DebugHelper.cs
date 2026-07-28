using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DebugHelper : MonoBehaviour
{
    public Canvas canvas;
    public TMP_Text debugText;
    private static Queue<string> strings = new Queue<string>();
    private static float counter;
    private static bool isOn;

    private void Awake()
    {
        canvas.enabled = false;
#if UNITY_EDITOR
        canvas.enabled = true;
#endif
    }

    public static void Log(string msg)
    {
        counter = 5f;
        isOn = true;
        strings.Enqueue(msg);
    }

    private void SetText()
    {
        debugText.text = debugText.text + "\n" + strings.Dequeue();
    }

    // Update is called once per frame
    void Update()
    {
        counter -= Time.unscaledDeltaTime;
        if (strings.Count > 0)
        {
            SetText();
        }

        if (counter <= 0 && isOn)
        {
            debugText.text = "";
            isOn = false;
        }
    }
}
