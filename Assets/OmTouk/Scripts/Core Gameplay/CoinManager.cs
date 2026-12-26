using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmTouk.Gameplay
{
    [DisallowMultipleComponent]
    public class CoinManager : MonoBehaviour
    {
        [Header("Scene Links")]
        public RaceManager raceManager;
        public Player_controller targetBoat;
        public RaceCountdownFinishUI raceUi;
        public Transform coinsRoot;

        readonly List<CoinCollectible> _coins = new List<CoinCollectible>();
        readonly HashSet<CoinCollectible> _collectedCoins = new HashSet<CoinCollectible>();

        public int CoinsCollected { get; private set; }
        public int TotalCoins => _coins.Count;
        public bool IsPracticeMode => raceManager != null && raceManager.IsPracticeMode;

        public event Action<int, int> OnCoinsChanged;

        void Awake()
        {
            FindMissingLinks();
            CacheCoins();
            SubscribeRaceEvents();
        }

        void OnEnable()
        {
            SubscribeRaceEvents();
        }

        void OnDisable()
        {
            UnsubscribeRaceEvents();
        }

        void Start()
        {
            ResetCoins();
        }

        public void CacheCoins()
        {
            _coins.Clear();

            CoinCollectible[] found;
            if (coinsRoot != null)
            {
                found = coinsRoot.GetComponentsInChildren<CoinCollectible>(true);
            }
            else
            {
                found = FindObjectsByType<CoinCollectible>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            }

            for (int i = 0; i < found.Length; i++)
            {
                CoinCollectible coin = found[i];
                if (coin == null) continue;
                coin.SetCoinManager(this);
                _coins.Add(coin);
            }
        }

        public bool IsPlayerBoat(Player_controller boat)
        {
            if (boat == null) return false;

            if (targetBoat == null && raceManager != null)
            {
                targetBoat = raceManager.playerBoat;
            }

            if (targetBoat == null)
            {
                targetBoat = Player_controller.FindPlayerBoat();
            }

            return targetBoat == null || boat == targetBoat;
        }

        public bool CollectCoin(CoinCollectible coin)
        {
            if (coin == null) return false;
            if (IsPracticeMode) return false;
            if (_collectedCoins.Contains(coin)) return false;

            _collectedCoins.Add(coin);
            CoinsCollected++;
            NotifyUi();
            return true;
        }

        public void ResetCoins()
        {
            CoinsCollected = 0;
            _collectedCoins.Clear();

            if (_coins.Count == 0)
            {
                CacheCoins();
            }

            for (int i = 0; i < _coins.Count; i++)
            {
                if (_coins[i] != null)
                {
                    _coins[i].ResetCoin();
                }
            }

            NotifyUi();
        }

        void SubscribeRaceEvents()
        {
            if (raceManager == null)
            {
                raceManager = FindFirstObjectByType<RaceManager>();
            }

            if (raceManager == null) return;

            raceManager.OnStateChanged -= OnRaceStateChanged;
            raceManager.OnStateChanged += OnRaceStateChanged;
            raceManager.OnRaceReset -= OnRaceReset;
            raceManager.OnRaceReset += OnRaceReset;
        }

        void UnsubscribeRaceEvents()
        {
            if (raceManager == null) return;

            raceManager.OnStateChanged -= OnRaceStateChanged;
            raceManager.OnRaceReset -= OnRaceReset;
        }

        void OnRaceStateChanged(RaceState state)
        {
            if (state == RaceState.PreRace || state == RaceState.Countdown)
            {
                ResetCoins();
            }
        }

        void OnRaceReset()
        {
            ResetCoins();
        }

        void NotifyUi()
        {
            if (raceUi == null)
            {
                raceUi = FindFirstObjectByType<RaceCountdownFinishUI>();
            }

            raceUi?.UpdateCoinDisplay(CoinsCollected, TotalCoins);
            OnCoinsChanged?.Invoke(CoinsCollected, TotalCoins);
        }

        void FindMissingLinks()
        {
            if (raceManager == null) raceManager = FindFirstObjectByType<RaceManager>();
            if (targetBoat == null) targetBoat = raceManager != null && raceManager.playerBoat != null
                ? raceManager.playerBoat
                : Player_controller.FindPlayerBoat();
            if (raceUi == null) raceUi = FindFirstObjectByType<RaceCountdownFinishUI>();
            if (coinsRoot == null)
            {
                GameObject rootGo = GameObject.Find("Course Coins");
                if (rootGo != null) coinsRoot = rootGo.transform;
            }
        }
    }
}
