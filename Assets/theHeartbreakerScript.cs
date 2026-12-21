using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using KModkit;
using System.Security.Cryptography;

public class theHeartbreakerScript : MonoBehaviour
{
    //Setup
    public KMAudio Audio;
    public KMBombInfo bomb;
    public KMBombModule module;

    public KMSelectable[] buttons;
    public KMSelectable sacrificeButton;
    public GameObject[] buttonObjs;
    public TextMesh[] textNumbers;
    public Material[] buttonMat;

    private int moduleId;
    private static int moduleIdCounter = 1;
    private bool moduleSolved;

    private bool firstClick = true;
    public Color originalColor;
    private List<int> _numberPositions = new List<int>();
    private bool isAnimating, isActive;
    private int submitDigit = 1;
    private int randomDigit;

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
        sacrificeButton.OnInteract += delegate ()
        {
            SacrificePress();
            return false;
        };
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
            StartCoroutine(FadeText(true));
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

    private void SacrificePress()
    {
        if (_numberPositions[24] == 0)
            return;
        if (_numberPositions[24] != submitDigit)
        {
            module.HandleStrike();
            StartCoroutine(FadeText(false));
            firstClick = true;
            return;
        }
        Debug.Log(_numberPositions[24]);
        _numberPositions[24] = -1;
        randomDigit = 24;

        var randomNonNullCard = Enumerable.Range(0, 24).Where(i => _numberPositions[i] != -1 && _numberPositions[i] != 0).PickRandom();
        int temp = _numberPositions[randomNonNullCard];
        _numberPositions[temp] = _numberPositions[24];
        _numberPositions[24] = temp;
        StartCoroutine(PingTile(24));
        StartCoroutine(PingTile(randomNonNullCard));

        submitDigit++;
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

    private IEnumerator FadeText(bool fadeOut)
    {
        isAnimating = true;
        var duration = 0.5f;
        var elapsed = 0f;
        int start = fadeOut ? 255 : 0;
        int end = fadeOut ? 0 : 255;
        while (elapsed < duration)
        {
            for (int i = 0; i < 25; i++)
                textNumbers[i].color = new Color32((byte)originalColor.r, (byte)originalColor.g, (byte)originalColor.b, (byte)Mathf.Lerp(start, end, elapsed / duration));
            yield return null;
            elapsed += Time.deltaTime;
        }
        for (int i = 0; i < 25; i++)
            textNumbers[i].color = new Color32((byte)originalColor.r, (byte)originalColor.g, (byte)originalColor.b, (byte)end);

        isAnimating = false;
    }

    private IEnumerator PingTile(int indexN)
    {
        isAnimating = true;
        Color targetColor = Color.blue;
        Color standardColor = new Color(0.8f, 0.639f, 0.388f, 1f);
        float elapsedTime = 0f;
        float duration = 0.25f;
        buttonObjs[indexN].GetComponent<MeshRenderer>().material = buttonMat[1];

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            buttonMat[1].color = Color.Lerp(standardColor, targetColor, elapsedTime / 0.1f);
            yield return null;
        }
        StartCoroutine(waitPeriod(0.5f));
        elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            buttonMat[1].color = Color.Lerp(targetColor, standardColor, elapsedTime / 0.1f);
            yield return null;
        }
        buttonObjs[indexN].GetComponent<MeshRenderer>().material = buttonMat[0];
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

    IEnumerator waitPeriod(float delay)
    {
        yield return new WaitForSeconds(delay);
    }
}
