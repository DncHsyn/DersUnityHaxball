using System.Collections;
using System.Collections.Generic;
using Mirror;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.SceneManagement;

namespace SlainAndSeasoned.Gameplay
{
    [RequireComponent(typeof(NetworkIdentity))]
    public class HaxballGameManager : NetworkBehaviour
    {
        #region Fields

        public static HaxballGameManager Instance { get; private set; }

        [Header("Scene References")]
        [FormerlySerializedAs("ball")]
        [SerializeField] private HaxballBall m_Ball;
        [FormerlySerializedAs("ballSpawnPoint")]
        [SerializeField] private Transform m_BallSpawnPoint;

        [Header("Spawn Points")]
        [FormerlySerializedAs("redSpawnPoints")]
        [SerializeField] private Transform[] m_RedSpawnPoints;
        [FormerlySerializedAs("blueSpawnPoints")]
        [SerializeField] private Transform[] m_BlueSpawnPoints;

        [Header("Match Settings")]
        [FormerlySerializedAs("matchDuration")]
        [SerializeField] private float m_MatchDuration = 180f;
        [FormerlySerializedAs("roundResetDelay")]
        [SerializeField] private float m_RoundResetDelay = 1.5f;

        [SyncVar] private int m_RedScore;
        [SyncVar] private int m_BlueScore;
        [SyncVar] private float m_TimeLeft;
        [SyncVar] private bool m_MatchRunning;
        [SyncVar] private bool m_RoundLocked;
        [SyncVar] private string m_StatusMessage = "Waiting...";

        public int RedScore => m_RedScore;
        public int BlueScore => m_BlueScore;
        public float TimeLeft => m_TimeLeft;
        public string StatusMessage => m_StatusMessage;
        public bool CanPlayersMove => m_MatchRunning && !m_RoundLocked;

        #endregion

        #region Unity Events

        private void Awake()
        {
            ResolveSceneReferences();
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            ResolveSceneReferences();

            m_RedScore = 0;
            m_BlueScore = 0;
            m_TimeLeft = m_MatchDuration;
            m_MatchRunning = true;
            m_RoundLocked = false;
            m_StatusMessage = "Kickoff!";

            ServerRepositionAll();
        }

        [ServerCallback]
        private void Update()
        {
            if (!m_MatchRunning)
            {
                return;
            }

            m_TimeLeft -= Time.deltaTime;

            if (m_TimeLeft <= 0f)
            {
                m_TimeLeft = 0f;
                m_MatchRunning = false;
                m_RoundLocked = true;

                if (m_RedScore > m_BlueScore)
                {
                    m_StatusMessage = "Red wins!";
                }
                else if (m_BlueScore > m_RedScore)
                {
                    m_StatusMessage = "Blue wins!";
                }
                else
                {
                    m_StatusMessage = "Draw!";
                }
            }
        }

        #endregion

        #region Public API

        [Server]
        public void ServerGoalScored(Team _scoringTeam)
        {
            if (!m_MatchRunning || m_RoundLocked)
            {
                return;
            }

            if (_scoringTeam == Team.Red)
            {
                m_RedScore++;
            }
            else
            {
                m_BlueScore++;
            }

            StartCoroutine(ServerGoalRoutine(_scoringTeam));
        }

        [Server]
        public void ServerRepositionAll()
        {
            ResolveSceneReferences();

            if (m_Ball != null && m_BallSpawnPoint != null)
            {
                m_Ball.ServerResetBall(m_BallSpawnPoint.position);
            }

            if (HaxballNetworkManager.Instance == null)
            {
                return;
            }

            List<HaxballPlayer> redPlayers = HaxballNetworkManager.Instance.GetPlayersByTeam(Team.Red);
            List<HaxballPlayer> bluePlayers = HaxballNetworkManager.Instance.GetPlayersByTeam(Team.Blue);

            for (int i = 0; i < redPlayers.Count; i++)
            {
                Vector3 spawnPos = GetSpawnPosition(Team.Red, i);
                redPlayers[i].ServerResetPlayer(spawnPos);
            }

            for (int i = 0; i < bluePlayers.Count; i++)
            {
                Vector3 spawnPos = GetSpawnPosition(Team.Blue, i);
                bluePlayers[i].ServerResetPlayer(spawnPos);
            }
        }

        #endregion

        #region Private Methods

        [Server]
        private Vector3 GetSpawnPosition(Team _team, int _index)
        {
            Transform[] points = _team == Team.Red ? m_RedSpawnPoints : m_BlueSpawnPoints;
            if (points != null && points.Length > 0)
            {
                return points[_index % points.Length].position;
            }

            return _team == Team.Red ? new Vector3(-5f, 0f, 0f) : new Vector3(5f, 0f, 0f);
        }

        private void ResolveSceneReferences()
        {
            if (m_Ball == null || !m_Ball.gameObject.scene.IsValid() || m_Ball.gameObject.scene != SceneManager.GetActiveScene())
            {
                HaxballBall sceneBall = FindFirstObjectByType<HaxballBall>();
                if (sceneBall != null)
                {
                    m_Ball = sceneBall;
                }
            }
        }

        #endregion

        #region Coroutines

        [Server]
        private IEnumerator ServerGoalRoutine(Team _scoringTeam)
        {
            m_RoundLocked = true;
            m_StatusMessage = _scoringTeam == Team.Red ? "Red Goal!" : "Blue Goal!";

            yield return new WaitForSeconds(m_RoundResetDelay);

            ServerRepositionAll();
            m_StatusMessage = "Kickoff!";
            m_RoundLocked = false;
        }

        #endregion
    }
}