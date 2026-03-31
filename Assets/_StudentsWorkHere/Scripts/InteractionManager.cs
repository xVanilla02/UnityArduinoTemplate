using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public enum InteractionType { Button, NFC, Distance }

public class InteractionManager : MonoBehaviour
{
    public static InteractionManager Instance { get; private set; }

    [Header("Interaction Budgets")]
    public int maxButton = 5;
    public int maxNFC = 3;
    public int maxDistance = 2;

    public float conversionRate = 0.0f;

    [Header("Randomization")]
    public int randomizeAfter = 4;

    public event System.Action<int> OnButtonInteraction;
    public event System.Action<int> OnNFCInteraction;
    public event System.Action<int> OnDistanceInteraction;
    public event System.Action OnReset;

    private int _totalDone;
    private int _buttonDone;
    private int _nfcDone;
    private int _distanceDone;
    private bool _randomized;
    private List<InteractionType> _allowedPool;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        ResetCounters();
        SerialPortManager.instance.OnRawDataReceived += HandleRawInput;
    }

    void ResetCounters()
    {
        _totalDone = 0;
        _buttonDone = 0;
        _nfcDone = 0;
        _distanceDone = 0;
        _randomized = false;
        _allowedPool = new List<InteractionType>
        {
            InteractionType.Button,
            InteractionType.NFC,
            InteractionType.Distance
        };
        OnReset?.Invoke();
        Debug.Log("[InteractionManager] Reset.");
    }

    // SerialPortManager sends one string at a time, e.g. "BTN:2" or "NFC:0"
    void HandleRawInput(string raw)
    {
        string[] parts = raw.Split(':');
        if (parts.Length != 2) return;
        if (!int.TryParse(parts[1], out int subId)) return;

        string rawType = parts[0].ToUpper();

        InteractionType type;
        switch (rawType)
        {
            case "BTN": type = InteractionType.Button; break;
            case "NFC": type = InteractionType.NFC; break;
            case "DIST": type = InteractionType.Distance; break;
            default:
                Debug.LogWarning($"[InteractionManager] Unknown type: {rawType}");
                return;
        }

        if (!TypeHasBudget(type))
        {
            Debug.Log($"[InteractionManager] {type} budget exhausted, ignoring.");
            return;
        }

        if (_randomized && !_allowedPool.Contains(type))
        {
            Debug.Log($"[InteractionManager] {type} not in allowed pool, ignoring.");
            return;
        }

        RegisterInteraction(type, subId);
    }

    void RegisterInteraction(InteractionType type, int subId)
    {
        _totalDone++;

        switch (type)
        {
            case InteractionType.Button:
                _buttonDone++;
                OnButtonInteraction?.Invoke(subId);
                Debug.Log($"[InteractionManager] Button {subId} | done: {_buttonDone}/{maxButton}");
                break;
            case InteractionType.NFC:
                _nfcDone++;
                OnNFCInteraction?.Invoke(subId);
                Debug.Log($"[InteractionManager] NFC {subId} | done: {_nfcDone}/{maxNFC}");
                break;
            case InteractionType.Distance:
                _distanceDone++;
                OnDistanceInteraction?.Invoke(subId);
                Debug.Log($"[InteractionManager] Distance {subId} | done: {_distanceDone}/{maxDistance}");
                break;
        }

        UpdatePool(type);

        if (!_randomized && _totalDone >= randomizeAfter)
            ActivateRandomization();

        if (_totalDone >= maxButton + maxNFC + maxDistance)
        {
            ResetCounters();
            return;
        }

        if (_randomized)
            PickAndSendNextType();

        LogState();
    }

    void UpdatePool(InteractionType type)
    {
        if (!TypeHasBudget(type))
        {
            _allowedPool.Remove(type);
            Debug.Log($"[InteractionManager] {type} removed from pool.");
        }
    }

    bool TypeHasBudget(InteractionType type) => type switch
    {
        InteractionType.Button => _buttonDone < maxButton,
        InteractionType.NFC => _nfcDone < maxNFC,
        InteractionType.Distance => _distanceDone < maxDistance,
        _ => false
    };

    void ActivateRandomization()
    {
        _randomized = true;
        Debug.Log("[InteractionManager] Randomization shift active.");
        PickAndSendNextType();
    }

    void PickAndSendNextType()
    {
        if (_allowedPool.Count == 0) return;

        InteractionType next = _allowedPool[Random.Range(0, _allowedPool.Count)];
        string[] typeStrings = _allowedPool.Select(TypeToString).ToArray();

        SerialPortManager.instance.SendSafe("ALLOW:" + string.Join(",", typeStrings));
        Debug.Log($"[InteractionManager] Next type: {next} | Pool: {string.Join(", ", typeStrings)}");
    }

    string TypeToString(InteractionType t) => t switch
    {
        InteractionType.Button => "BTN",
        InteractionType.NFC => "NFC",
        InteractionType.Distance => "DIST",
        _ => ""
    };

    public (int total, int button, int nfc, int distance) GetCounts()
        => (_totalDone, _buttonDone, _nfcDone, _distanceDone);

    public bool IsRandomized => _randomized;

    void LogState()
    {
        Debug.Log($"[State] Total:{_totalDone} | BTN:{_buttonDone}/{maxButton} " +
                  $"NFC:{_nfcDone}/{maxNFC} DIST:{_distanceDone}/{maxDistance} | " +
                  $"Randomized:{_randomized}");
    }

    void OnDestroy()
    {
        if (SerialPortManager.instance != null)
            SerialPortManager.instance.OnRawDataReceived -= HandleRawInput;
    }
}