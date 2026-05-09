using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace SlainAndSeasoned.UI
{
    public class SimpleMatchUI : MonoBehaviour
    {
        #region Fields

        [Header("Network")]
        [FormerlySerializedAs("addressInput")]
        [SerializeField] private TMP_InputField m_AddressInput;

        [Header("Texts")]
        [FormerlySerializedAs("scoreText")]
        [SerializeField] private TMP_Text m_ScoreText;
        [FormerlySerializedAs("timerText")]
        [SerializeField] private TMP_Text m_TimerText;
        [FormerlySerializedAs("statusText")]
        [SerializeField] private TMP_Text m_StatusText;
        [FormerlySerializedAs("connectionText")]
        [SerializeField] private TMP_Text m_ConnectionText;

        [Header("Optional Buttons")]
        [SerializeField] private Button m_HostButton;
        [SerializeField] private Button m_ClientButton;
        [SerializeField] private Button m_StopButton;

        #endregion

        #region Unity Events

        private void Awake()
        {
            AutoBindButtons();
            WireButtonCallbacks();
        }

        private void Update()
        {
            SlainAndSeasoned.Gameplay.HaxballGameManager gameManager = SlainAndSeasoned.Gameplay.HaxballGameManager.Instance;
            if (gameManager != null)
            {
                if (m_ScoreText != null)
                {
                    m_ScoreText.text = $"{gameManager.RedScore} - {gameManager.BlueScore}";
                }

                if (m_TimerText != null)
                {
                    m_TimerText.text = FormatTime(gameManager.TimeLeft);
                }

                if (m_StatusText != null)
                {
                    m_StatusText.text = gameManager.StatusMessage;
                }
            }

            if (m_ConnectionText == null)
            {
                return;
            }

            if (NetworkServer.active && NetworkClient.isConnected)
            {
                m_ConnectionText.text = "Host";
            }
            else if (NetworkClient.isConnected)
            {
                m_ConnectionText.text = "Client";
            }
            else
            {
                m_ConnectionText.text = "Offline";
            }
        }

        #endregion

        #region Public API

        public void StartHost()
        {
            if (NetworkManager.singleton == null)
            {
                return;
            }

            if (NetworkServer.active || NetworkClient.isConnected)
            {
                Debug.LogWarning("Host/Client zaten calisiyor. Once Stop ile kapatin.");
                return;
            }

            NetworkManager.singleton.StartHost();
            Debug.Log("StartHost tetiklendi.");
        }

        public void StartClient()
        {
            if (NetworkManager.singleton == null)
            {
                return;
            }

            if (NetworkClient.isConnected)
            {
                Debug.LogWarning("Client zaten bagli.");
                return;
            }

            if (NetworkServer.active)
            {
                Debug.LogWarning("Server aktifken StartClient cagrildi. Host modundaysaniz buna gerek yok.");
                return;
            }

            if (m_AddressInput != null && !string.IsNullOrWhiteSpace(m_AddressInput.text))
            {
                NetworkManager.singleton.networkAddress = m_AddressInput.text.Trim();
            }
            else
            {
                NetworkManager.singleton.networkAddress = "localhost";
            }

            NetworkManager.singleton.StartClient();
            Debug.Log($"StartClient tetiklendi. Address: {NetworkManager.singleton.networkAddress}");
        }

        public void StopNetwork()
        {
            if (NetworkManager.singleton == null)
            {
                return;
            }

            if (NetworkServer.active && NetworkClient.isConnected)
            {
                NetworkManager.singleton.StopHost();
            }
            else if (NetworkClient.isConnected)
            {
                NetworkManager.singleton.StopClient();
            }
            else if (NetworkServer.active)
            {
                NetworkManager.singleton.StopServer();
            }

            Debug.Log("StopNetwork tetiklendi.");
        }

        #endregion

        #region Private Methods

        private string FormatTime(float _timeSeconds)
        {
            int totalSeconds = Mathf.CeilToInt(_timeSeconds);
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            return $"{minutes:00}:{seconds:00}";
        }

        private void AutoBindButtons()
        {
            if (m_HostButton == null)
            {
                GameObject hostObject = GameObject.Find("Host");
                if (hostObject != null)
                {
                    m_HostButton = hostObject.GetComponent<Button>();
                }
            }

            if (m_ClientButton == null)
            {
                GameObject clientObject = GameObject.Find("Client");
                if (clientObject != null)
                {
                    m_ClientButton = clientObject.GetComponent<Button>();
                }
            }

            if (m_StopButton == null)
            {
                GameObject stopObject = GameObject.Find("Stop");
                if (stopObject != null)
                {
                    m_StopButton = stopObject.GetComponent<Button>();
                }
            }
        }

        private void WireButtonCallbacks()
        {
            WireButton(m_HostButton, StartHost);
            WireButton(m_ClientButton, StartClient);
            WireButton(m_StopButton, StopNetwork);
        }

        private void WireButton(Button _button, UnityEngine.Events.UnityAction _action)
        {
            if (_button == null)
            {
                return;
            }

            // Sahnedeki kalici event varsa ona dokunma; bos ise runtime bagla.
            if (_button.onClick.GetPersistentEventCount() == 0)
            {
                _button.onClick.RemoveListener(_action);
                _button.onClick.AddListener(_action);
            }
        }

        #endregion
    }
}