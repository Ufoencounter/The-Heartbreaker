using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using KModkit;

public class theHeartbreakerScript : MonoBehaviour
{
    //Setup
    public KMAudio Audio;
    public KMBombInfo bomb;
    public KMBombModule module;

    public KMSelectable[] buttons;
    public GameObject[] buttonObjs;
    public TextMesh[] textNumbers;

    private int moduleId;
    private static int moduleIdCounter = 1;
    private bool moduleSolved;

    private bool firstClick = true;
    public Color originalColor;
    private List<int> _numberPositions = new List<int>();
    private bool isAnimating, isActive;

    private void Awake()
    {
        moduleId = moduleIdCounter++;
        for (int i = 0; i < buttons.Length; i++)
        {
            int j = i;
            buttons[i].OnInteract += delegate ()
            {
                ButtonPress(j);
                return false;
            };
        }
    }

    private void Start()
    {
        // Shuffle the button numbers
        _numberPositions = Enumerable.Range(1, 24).ToArray().Shuffle().ToList(); // Shuffle the numbers 0 to 24...
        _numberPositions.Add(0); // Then add a "0" for the blank space

        // if it's blank, disable it, otherwise change the number
        for (int i = 0; i < _numberPositions.Count; i++)
        {
            if (_numberPositions[i] == 0)
                buttonObjs[i].SetActive(false);
            else
                textNumbers[i].text = _numberPositions[i].ToString();
        }
    }

    private void ButtonPress(int pos)
    {
        buttons[pos].AddInteractionPunch(0.5f);
        if (moduleSolved || isAnimating)
            return;
        if (firstClick)
        {
            firstClick = false;
            StartCoroutine(FadeText());
            return;
        }

        // Check if the gap is adjacent to the currently pressed button
        var adjs = GetAdjacents(pos);
        var gap = _numberPositions.IndexOf(0);
        if (adjs.Contains(gap))
        {
            Audio.PlaySoundAtTransform("tile", buttons[pos].transform);
            StartCoroutine(ExecuteSwap(pos, gap));
        }
        else
        {
            Audio.PlaySoundAtTransform("buzzer", buttons[pos].transform);
        }
    }

    private IEnumerator ExecuteSwap(int aIx, int bIx)
    {
        isAnimating = true;
        // Perform the animation to move the button from original position to the gap
        var duration = 0.1f;
        var elapsed = 0f;
        var posA = GetTileLocation(aIx);
        var posB = GetTileLocation(bIx);
        while (elapsed < duration)
        {
            buttonObjs[aIx].transform.localPosition = new Vector3(Easing.InOutQuad(elapsed, posA.x, posB.x, duration), 0, Easing.InOutQuad(elapsed, posA.z, posB.z, duration));
            yield return null;
            elapsed += Time.deltaTime;
        }

        // Set the button back to its original position, disable it, then enable the other button with the proper info set
        buttonObjs[aIx].transform.localPosition = new Vector3(posA.x, 0, posA.z);
        int numA = _numberPositions[aIx];
        int numB = _numberPositions[bIx];
        _numberPositions[aIx] = numB;
        _numberPositions[bIx] = numA;
        buttonObjs[aIx].SetActive(false);
        buttonObjs[bIx].SetActive(true);
        textNumbers[bIx].text = _numberPositions[bIx].ToString();
        isAnimating = false;
    }

    private IEnumerator FadeText()
    {
        isAnimating = true;
        for (int i = 0; i < textNumbers.Length; i++)
        {
            Color orignalColor = textNumbers[i].color;
            float elapsedTime = 0f;

            while (elapsedTime < 0.1f)
            {
                //https://www.youtube.com/watch?v=WiUUW9RSa5Yv I think I deadass forgot.
                elapsedTime += Time.deltaTime;
                float newAlpha = Mathf.Lerp(originalColor.a, 0f, elapsedTime / 0.5f);
                textNumbers[i].color = new Color(originalColor.r, originalColor.g, originalColor.b, newAlpha);
                yield return null;
            }
        }
        isAnimating = false;
    }

    private Vector3 GetTileLocation(int pos)
    {
        var x = ((pos % 5) - 2) * 0.02f;
        var z = ((pos / 5) - 2) * -0.02f;
        return new Vector3(x, 0, z);
    }

    private IEnumerable<int> GetAdjacents(int pos)
    {
        if (pos % 5 > 0)
            yield return pos - 1;
        if (pos % 5 < 4)
            yield return pos + 1;
        if (pos / 5 > 0)
            yield return pos - 5;
        if (pos / 5 < 4)
            yield return pos + 5;
    }
}
