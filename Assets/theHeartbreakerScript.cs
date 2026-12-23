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
    public KMSelectable sacrificeButton;
    public GameObject[] buttonObjs;
    public TextMesh[] textNumbers;
    public TextMesh timerText;
    public Material[] buttonMat;
    private Coroutine timerCoroutine;

    private int moduleId;
    private static int moduleIdCounter = 1;
    private bool moduleSolved;

    private bool fadeClick, firstClick, timeRunning;
    public Color originalColor;
    private List<int> _numberPositions = new List<int>();
    private List<int> _colorPositions = new List<int>();
    private bool isAnimating, isActive;
    private int submitDigit = 1;
    public int timeLeft = 300;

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
        fullReset();
    }

    private void fullReset()
    {
        // Shuffle the button numbers
        submitDigit = 1;
        timeLeft = 300;
        timerText.text = timeLeft.ToString();
        firstClick = true;
        fadeClick = true;
        timeRunning = false;
        _numberPositions = Enumerable.Range(1, 24).ToArray().Shuffle().ToList(); // Shuffle the numbers 0 to 24...
        _numberPositions.Add(0); // Then add a "0" for the blank space
        _colorPositions = Enumerable.Repeat(0, 24).ToList();
        _colorPositions.Add(-1);
        Debug.LogFormat("[The Heartbreaker #{0}] Board:", moduleId);
        for (int r = 0; r < 5; r++)
        {
            Debug.LogFormat("[The Heartbreaker #{0}] {1} {2} {3} {4} {5}", moduleId, _numberPositions[5 * r].ToString("00"), _numberPositions[1 + 5 * r].ToString("00"), _numberPositions[2 + 5 * r].ToString("00"), _numberPositions[3 + 5 * r].ToString("00"), _numberPositions[4 + 5 * r].ToString("00"));
        }
        // if it's blank, disable it, otherwise change the number
        for (int i = 0; i < _numberPositions.Count; i++)
        {
            buttonObjs[i].GetComponent<MeshRenderer>().material = buttonMat[0];
            buttonObjs[i].transform.localPosition = GetTileLocation(i);
            buttonObjs[i].SetActive(_numberPositions[i] != 0);
            textNumbers[i].text = _numberPositions[i].ToString();
        }
        StartCoroutine(FadeText(true));
    }

    private void ButtonPress(int pos)
    {
        buttons[pos].AddInteractionPunch(0.5f);
        if (moduleSolved || isAnimating)
            return;
        if (fadeClick){
            fadeClick = false;
            StartCoroutine(FadeText(false));
            timerCoroutine = StartCoroutine(StartTimer());
            return;
        }
        if (firstClick){
            StartCoroutine(FadeText(true));
            firstClick = false;
            Debug.Log(timeRunning);
            if (!timeRunning)
            timerCoroutine = StartCoroutine(StartTimer());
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
        if (moduleSolved || isAnimating || _numberPositions[24] == 0)
            return;
        //Debug.Log(_numberPositions[24] != submitDigit);
        if (_numberPositions[24] != submitDigit)
        {
            module.HandleStrike();
            StartCoroutine(FadeText(false));
            if (timerCoroutine != null)
                StopCoroutine(timerCoroutine);
            firstClick = true;
            timeRunning = false;
            return;
        }

        _numberPositions[24] = -1;
        _colorPositions[24] = 1;
        textNumbers[24].text = "";
        buttonObjs[24].GetComponent<MeshRenderer>().material = buttonMat[1];

        submitDigit++;
        if (submitDigit == 25)
        {
            moduleSolved = true;
            GetComponent<KMBombModule>().HandlePass();
            Audio.PlaySoundAtTransform("SolveSoundUnity", transform);
            if (timerCoroutine != null)
                StopCoroutine(timerCoroutine);
            timerCoroutine = null;
            return;
        }

        Debug.LogFormat("[The Heartbreaker #{0}] Board:", moduleId);
        for (int r = 0; r < 5; r++)
        {
            Debug.LogFormat("[The Heartbreaker #{0}] {1} {2} {3} {4} {5}", moduleId, _numberPositions[5 * r].ToString("00"), _numberPositions[1 + 5 * r].ToString("00"), _numberPositions[2 + 5 * r].ToString("00"), _numberPositions[3 + 5 * r].ToString("00"), _numberPositions[4 + 5 * r].ToString("00"));
        }
        int pos = _numberPositions.IndexOf(_numberPositions.Where(i => i > 0).Min());
        Debug.LogFormat("[The HeartBreaker #{0}] The next digit, {1}, is at {2}.", moduleId, submitDigit, GetCoord(pos));
    }

    private string GetCoord(int pos)
    {
        return "ABCDE"[pos % 5].ToString() + ((pos / 5) + 1).ToString();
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
        int colA = _colorPositions[aIx];
        int colB = _colorPositions[bIx];
        _colorPositions[aIx] = colB;
        _colorPositions[bIx] = colA;
        buttonObjs[aIx].SetActive(false);
        buttonObjs[bIx].SetActive(true);
        var str = _numberPositions[bIx] == -1 ? "" : _numberPositions[bIx].ToString();
        textNumbers[bIx].text = str;
        buttonObjs[bIx].GetComponent<MeshRenderer>().material = buttonMat[_colorPositions[bIx]];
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

    private IEnumerator StartTimer()
    {
        timeRunning = true;
        while (timeLeft > 0 && !moduleSolved)
        {
            timeLeft -= 1;
            timerText.text = timeLeft.ToString();
            Audio.PlaySoundAtTransform("tick", timerText.transform);
            yield return new WaitForSeconds(1f);
        }
        if (moduleSolved)
            yield break;

        module.HandleStrike();
        StartCoroutine(FadeText(false));
        fullReset();
        yield return null;
    }

    IEnumerator waitPeriod(float delay)
    {
        yield return new WaitForSeconds(delay);
    }

#pragma warning disable 0414
    private readonly string TwitchHelpMessage = "";
#pragma warning restore 0414

    private IEnumerator ProcessTwitchCommand(string command)
    {
        yield break;
    }
    //All force solve code is made by Quinn Wuest

    private class PuzzleState
    {
        public int Target;
        public int Gap;
        public List<int> Moves;

        public PuzzleState(int target, int gap, List<int> moves)
        {
            Target = target;
            Gap = gap;
            Moves = moves;
        }
    }

    private IEnumerator TwitchHandleForcedSolve()
    {
        while (isAnimating)
            yield return true;
        if (firstClick && !moduleSolved)
        {
            int pos = _numberPositions.FindIndex(n => n != 0);
            buttons[pos].OnInteract();
            while (isAnimating)
                yield return true;
        }
        while (!moduleSolved)
        {
            while (isAnimating)
                yield return null;
            if (moduleSolved)
                yield break;
            int targetPos = _numberPositions.IndexOf(submitDigit);
            int gapPos = _numberPositions.IndexOf(0);

            if (targetPos == -1 || gapPos == -1)
                throw new InvalidOperationException("Invalid board state");

            var moves = FindPath(targetPos, gapPos);
            if (moves == null)
                throw new InvalidOperationException("No path found");

            foreach (var move in moves)
            {
                buttons[move].OnInteract();
                yield return new WaitForSeconds(0.1f);
                while (isAnimating)
                    yield return null;
            }
            sacrificeButton.OnInteract();
            yield return new WaitForSeconds(0.25f);
            while (isAnimating)
                yield return null;
        }
    }

    private List<int> FindPath(int targetPos, int gapPos)
    {
        var q = new Queue<PuzzleState>();
        var visited = new HashSet<int>();
        q.Enqueue(new PuzzleState(targetPos, gapPos, new List<int>()));
        visited.Add(targetPos * 25 + gapPos);
        while (q.Count > 0)
        {
            var qi = q.Dequeue();
            if (qi.Target == 24)
                return qi.Moves;
            foreach (int adj in GetAdjacents(qi.Gap))
            {
                int newTarget = adj == qi.Target ? qi.Gap : qi.Target;
                int newGap = adj;
                int key = newTarget * 25 + newGap;
                if (!visited.Add(key))
                    continue;
                var newMoves = new List<int>(qi.Moves);
                newMoves.Add(adj);
                q.Enqueue(new PuzzleState(newTarget, newGap, newMoves));
            }
        }
        return null;
    }
}
