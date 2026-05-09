using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace SlainAndSeasoned.Gameplay
{
    public class HaxballNetworkManager : NetworkManager
    {
        #region Fields

        public static HaxballNetworkManager Instance => singleton as HaxballNetworkManager;

        public readonly List<HaxballPlayer> Players = new();

        private int m_NextPlayerIndex;

        #endregion

        #region Unity Events

        public override void Awake()
        {
            EnsureTransportAssigned();
            base.Awake();
        }

        private void OnValidate()
        {
            EnsureTransportAssigned();
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            m_NextPlayerIndex = 0;
            Players.Clear();
        }

        public override void OnStopServer()
        {
            Players.Clear();
            m_NextPlayerIndex = 0;
            base.OnStopServer();
        }

        public override void OnServerAddPlayer(NetworkConnectionToClient _connection)
        {
            if (playerPrefab == null)
            {
                Debug.LogError("Player Prefab eksik. NetworkManager.playerPrefab atanmali.");
                return;
            }

            GameObject playerObject = Instantiate(playerPrefab);
            HaxballPlayer player = playerObject.GetComponent<HaxballPlayer>();
            if (player == null)
            {
                Debug.LogError("Player prefab'i uzerinde HaxballPlayer yok.");
                Destroy(playerObject);
                return;
            }

            Team team = (m_NextPlayerIndex % 2 == 0) ? Team.Red : Team.Blue;
            string playerName = $"Player {m_NextPlayerIndex + 1}";
            m_NextPlayerIndex++;

            player.ServerSetInitialData(team, playerName);
            NetworkServer.AddPlayerForConnection(_connection, playerObject);

            if (HaxballGameManager.Instance != null)
            {
                HaxballGameManager.Instance.ServerRepositionAll();
            }
        }

        public override void OnServerDisconnect(NetworkConnectionToClient _connection)
        {
            base.OnServerDisconnect(_connection);

            if (HaxballGameManager.Instance != null)
            {
                HaxballGameManager.Instance.ServerRepositionAll();
            }
        }

        #endregion

        #region Private Methods

        private void EnsureTransportAssigned()
        {
            if (transport != null)
            {
                return;
            }

            Transport localTransport = GetComponent<Transport>();
            if (localTransport == null)
            {
                localTransport = GetComponentInChildren<Transport>(true);
            }

            if (localTransport != null)
            {
                transport = localTransport;
            }
        }

        #endregion

        #region Public API

        [Server]
        public void RegisterPlayer(HaxballPlayer _player)
        {
            if (_player != null && !Players.Contains(_player))
            {
                Players.Add(_player);
            }
        }

        [Server]
        public void UnregisterPlayer(HaxballPlayer _player)
        {
            if (_player != null)
            {
                Players.Remove(_player);
            }
        }

        [Server]
        public List<HaxballPlayer> GetPlayersByTeam(Team _team)
        {
            List<HaxballPlayer> teamPlayers = new();
            for (int i = 0; i < Players.Count; i++)
            {
                HaxballPlayer player = Players[i];
                if (player != null && player.Team == _team)
                {
                    teamPlayers.Add(player);
                }
            }

            teamPlayers.Sort(static (a, b) => a.netId.CompareTo(b.netId));
            return teamPlayers;
        }

        #endregion
    }
}