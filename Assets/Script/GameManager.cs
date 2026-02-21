using UnityEngine;
using UnityEngine.InputSystem;

public class GameManager : MonoBehaviour
{
    public enum State { WaitingToStart, Playing, Won, Lost }
    public enum GameMode { ScoreSize, Crowd }

    public static GameManager I { get; private set; }
    public static bool GameplayRunning { get; private set; }

    [Header("Mode")]
    public GameMode mode = GameMode.ScoreSize;

    [Header("Refs")]
    public LevelLoader levelLoader;

    [Tooltip("ScoreSize: player thật. Crowd: thường là CrowdRig (object điều khiển).")]
    public Transform playerRoot;

    [Tooltip("Chỉ dùng ở mode ScoreSize.")]
    public PlayerScoreSizeController playerStats;

    [Tooltip("Chỉ dùng ở mode Crowd.")]
    public CrowdController crowd;

    [Header("Animation")]
    [Tooltip("Nếu để trống, GameManager sẽ tự tìm PlayerAnimDriver trong playerRoot.")]
    public PlayerAnimDriver playerAnim;

    [Header("UI")]
    public GameObject holdToStartUI;
    public GameObject winPanelUI;

    [Header("Lose Option (optional)")]
    [Tooltip("ON = show lose panel + Retry button. OFF = tap screen to retry (không auto reload ngay để còn thấy anim Die).")]
    public bool useLosePanel = false;
    public GameObject losePanelUI;

    [Header("Progress")]
    public int startLevelIndex = 1;
    public bool saveProgress = true;
    const string KEY_LEVEL = "LEVEL_INDEX";

    State _state;
    Vector3 _startPos;
    Quaternion _startRot;
    bool _cached;

    void Awake()
    {
        if (I && I != this) { Destroy(gameObject); return; }
        I = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        int levelIndex = saveProgress ? PlayerPrefs.GetInt(KEY_LEVEL, startLevelIndex) : startLevelIndex;
        if (levelLoader) levelLoader.LoadLevel(levelIndex);

        AutoBindRefs();
        CacheStartPoseIfNeeded();
        EnterWaiting();
    }

    void Update()
    {
        var pointer = Pointer.current;
        if (pointer == null) return;

        // Waiting: tap để chạy
        if (_state == State.WaitingToStart)
        {
            if (pointer.press.wasPressedThisFrame)
                StartGame();
            return;
        }

        // Lost (khi useLosePanel OFF): tap để retry (giữ die anim xong mới retry)
        if (_state == State.Lost && !useLosePanel)
        {
            if (pointer.press.wasPressedThisFrame)
                EnterWaiting(); // về idle + reset attempt
            return;
        }
    }

    void AutoBindRefs()
    {
        if (mode == GameMode.ScoreSize)
        {
            if (!playerStats)
                playerStats = FindObjectOfType<PlayerScoreSizeController>(true);

            if (!playerRoot && playerStats)
                playerRoot = playerStats.transform;

            if (!playerRoot)
            {
                var prc = FindObjectOfType<PlayerRunnerController>(true);
                if (prc) playerRoot = prc.transform;
            }
        }
        else
        {
            if (!crowd)
                crowd = FindObjectOfType<CrowdController>(true);

            if (!playerRoot)
            {
                if (crowd && crowd.followTarget) playerRoot = crowd.followTarget;
                else
                {
                    var prc = FindObjectOfType<PlayerRunnerController>(true);
                    if (prc) playerRoot = prc.transform;
                }
            }
        }

        if (!playerAnim && playerRoot)
            playerAnim = playerRoot.GetComponentInChildren<PlayerAnimDriver>(true);
    }

    void CacheStartPoseIfNeeded()
    {
        if (_cached) return;
        if (!playerRoot) return;

        _startPos = playerRoot.position;
        _startRot = playerRoot.rotation;
        _cached = true;
    }

    void EnterWaiting()
    {
        _state = State.WaitingToStart;
        GameplayRunning = false;

        if (holdToStartUI) holdToStartUI.SetActive(true);
        if (winPanelUI) winPanelUI.SetActive(false);
        if (losePanelUI) losePanelUI.SetActive(false);

        ResetForNewAttempt();

        // bắt đầu game mà chưa hold-to-play => Idle
        playerAnim?.ToIdle(true);
    }

    void StartGame()
    {
        _state = State.Playing;
        GameplayRunning = true;

        if (holdToStartUI) holdToStartUI.SetActive(false);
        if (winPanelUI) winPanelUI.SetActive(false);
        if (losePanelUI) losePanelUI.SetActive(false);

        // bấm vào bắt đầu chạy => Run
        playerAnim?.SetRunning(true);
    }

    void ResetForNewAttempt()
    {
        AutoBindRefs();
        CacheStartPoseIfNeeded();

        if (playerRoot)
        {
            playerRoot.position = _startPos;
            playerRoot.rotation = _startRot;

            var prc = playerRoot.GetComponent<PlayerRunnerController>();
            if (prc) prc.SnapTargetToCurrent();
        }

        if (mode == GameMode.ScoreSize)
        {
            if (playerStats) playerStats.ResetToStart();
        }
        else
        {
            if (crowd) crowd.ResetToStart();
        }
    }

    public void OnReachedFinish()
    {
        if (_state != State.Playing) return;

        _state = State.Won;
        GameplayRunning = false;

        if (winPanelUI) winPanelUI.SetActive(true);
        if (losePanelUI) losePanelUI.SetActive(false);

        // Win: lặp cho đến khi player bấm Continue
        playerAnim?.PlayWinLoop();
    }

    public void ContinueNextLevel()
    {
        if (!levelLoader) return;

        levelLoader.LoadNextLevel();
        if (saveProgress) PlayerPrefs.SetInt(KEY_LEVEL, levelLoader.CurrentLevelIndex);

        playerStats = null;
        crowd = null;
        playerRoot = null;
        playerAnim = null;
        _cached = false;

        AutoBindRefs();
        CacheStartPoseIfNeeded();
        EnterWaiting();
    }

    public void OnPlayerDied()
    {
        if (_state != State.Playing) return;

        _state = State.Lost;
        GameplayRunning = false;

        if (winPanelUI) winPanelUI.SetActive(false);

        // Die: chạy 1 lần rồi dừng
        playerAnim?.PlayDieOnce();

        // Nếu có lose panel thì show, không thì dùng tap-to-retry (Update sẽ xử lý)
        if (useLosePanel && losePanelUI) losePanelUI.SetActive(true);
        else if (holdToStartUI) holdToStartUI.SetActive(true);
    }

    // Button Retry gọi hàm này (khi useLosePanel = true)
    public void RetryCurrentLevel()
    {
        if (!levelLoader) return;

        levelLoader.LoadLevel(levelLoader.CurrentLevelIndex);

        playerStats = null;
        crowd = null;
        playerRoot = null;
        playerAnim = null;
        _cached = false;

        AutoBindRefs();
        CacheStartPoseIfNeeded();
        EnterWaiting();
    }
}
