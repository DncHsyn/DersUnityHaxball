using Mirror;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace SlainAndSeasoned.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(NetworkIdentity))]
    [RequireComponent(typeof(PlayerInput))]
    public class HaxballPlayer : NetworkBehaviour
    {
        #region Fields

        private const string k_MoveActionName = "Move";
        private const string k_KickActionName = "Attack";
        private const float k_MinDirectionSqrMagnitude = 0.001f;

        [Header("Movement")]
        [FormerlySerializedAs("moveSpeed")]
        [SerializeField] private float m_MoveSpeed = 7f;
        [FormerlySerializedAs("acceleration")]
        [SerializeField] private float m_Acceleration = 30f;
        [FormerlySerializedAs("maxSpeed")]
        [SerializeField] private float m_MaxSpeed = 7f;

        [Header("Kick")]
        [FormerlySerializedAs("kickRange")]
        [SerializeField] private float m_KickRange = 1.2f;
        [FormerlySerializedAs("kickForce")]
        [SerializeField] private float m_KickForce = 10f;
        [FormerlySerializedAs("kickCooldown")]
        [SerializeField] private float m_KickCooldown = 0.25f;
        [FormerlySerializedAs("ballLayer")]
        [SerializeField] private LayerMask m_BallLayer;

        [Header("Input")]
        [SerializeField] private InputActionReference m_MoveAction;
        [SerializeField] private InputActionReference m_KickAction;
        [SerializeField] private PlayerInput m_PlayerInput;

        [Header("Visual")]
        [FormerlySerializedAs("spriteRenderer")]
        [SerializeField] private SpriteRenderer m_SpriteRenderer;
        [FormerlySerializedAs("redColor")]
        [SerializeField] private Color m_RedColor = new(0.95f, 0.25f, 0.25f);
        [FormerlySerializedAs("blueColor")]
        [SerializeField] private Color m_BlueColor = new(0.25f, 0.45f, 0.95f);

        [SyncVar(hook = nameof(OnTeamChanged))]
        private Team m_Team;

        [SyncVar]
        private string m_PlayerDisplayName;

        private Rigidbody2D m_Rigidbody;
        private InputAction m_CachedMoveAction;
        private InputAction m_CachedKickAction;

        private Vector2 m_LocalInput;
        private bool m_LocalKickQueued;

        private Vector2 m_ServerInput;
        private bool m_ServerKickRequested;
        private float m_NextKickTime;

        private Vector2 m_LastLookDirection = Vector2.right;

        public Team Team => m_Team;
        public string PlayerDisplayName => m_PlayerDisplayName;

        #endregion

        #region Unity Events

        private void Awake()
        {
            m_Rigidbody = GetComponent<Rigidbody2D>();
            if (m_PlayerInput == null)
            {
                m_PlayerInput = GetComponent<PlayerInput>();
            }

            if (m_SpriteRenderer == null)
            {
                m_SpriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            ConfigurePhysicsAuthority();

            if (HaxballNetworkManager.Instance != null)
            {
                HaxballNetworkManager.Instance.RegisterPlayer(this);
            }
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ConfigurePhysicsAuthority();
            ApplyTeamColor(m_Team);
            ConfigurePlayerInputForOwnership();
        }

        public override void OnStartLocalPlayer()
        {
            base.OnStartLocalPlayer();
            ConfigurePlayerInputForOwnership();
            EnableLocalInputActions();

            LocalCameraFollow localCameraFollow = Camera.main != null ? Camera.main.GetComponent<LocalCameraFollow>() : null;
            if (localCameraFollow != null)
            {
                localCameraFollow.SetTarget(transform);
            }
        }

        public override void OnStopLocalPlayer()
        {
            DisableLocalInputActions();
            base.OnStopLocalPlayer();
        }

        public override void OnStopServer()
        {
            if (HaxballNetworkManager.Instance != null)
            {
                HaxballNetworkManager.Instance.UnregisterPlayer(this);
            }

            base.OnStopServer();
        }

        [ClientCallback]
        private void Update()
        {
            if (!isLocalPlayer)
            {
                return;
            }

            m_LocalInput = m_CachedMoveAction != null ? m_CachedMoveAction.ReadValue<Vector2>() : Vector2.zero;
            m_LocalInput = Vector2.ClampMagnitude(m_LocalInput, 1f);

            if (m_LocalInput.sqrMagnitude > k_MinDirectionSqrMagnitude)
            {
                m_LastLookDirection = m_LocalInput.normalized;
            }

            if (m_CachedKickAction != null && m_CachedKickAction.WasPressedThisFrame())
            {
                m_LocalKickQueued = true;
            }
        }

        [ClientCallback]
        private void FixedUpdate()
        {
            if (isLocalPlayer)
            {
                bool kickThisTick = m_LocalKickQueued;
                m_LocalKickQueued = false;
                CmdSetInput(m_LocalInput, kickThisTick);
            }

            if (isServer)
            {
                ServerSimulateMovement();
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, m_KickRange);
        }

        #endregion

        #region Public API

        [Server]
        public void ServerSetInitialData(Team _newTeam, string _newPlayerName)
        {
            m_Team = _newTeam;
            m_PlayerDisplayName = _newPlayerName;
        }

        [Server]
        public void ServerResetPlayer(Vector3 _position)
        {
            transform.position = _position;
            m_Rigidbody.linearVelocity = Vector2.zero;
            m_Rigidbody.angularVelocity = 0f;
            m_ServerInput = Vector2.zero;
            m_ServerKickRequested = false;
        }

        #endregion

        #region Private Methods

        private void EnableLocalInputActions()
        {
            if (m_PlayerInput != null)
            {
                m_PlayerInput.enabled = true;
                m_PlayerInput.ActivateInput();
                if (m_PlayerInput.actions != null)
                {
                    m_PlayerInput.SwitchCurrentActionMap("Player");
                }
            }

            if (m_PlayerInput != null && m_PlayerInput.actions != null)
            {
                m_CachedMoveAction = m_PlayerInput.actions.FindAction(k_MoveActionName);
                m_CachedKickAction = m_PlayerInput.actions.FindAction(k_KickActionName);
            }

            if (m_CachedMoveAction == null && m_MoveAction != null)
            {
                m_CachedMoveAction = m_MoveAction.action;
            }

            if (m_CachedKickAction == null && m_KickAction != null)
            {
                m_CachedKickAction = m_KickAction.action;
            }

            m_CachedMoveAction?.Enable();
            m_CachedKickAction?.Enable();
        }

        private void DisableLocalInputActions()
        {
            m_CachedMoveAction?.Disable();
            m_CachedKickAction?.Disable();
            if (m_PlayerInput != null)
            {
                m_PlayerInput.DeactivateInput();
            }
        }

        private void ConfigurePlayerInputForOwnership()
        {
            if (m_PlayerInput == null)
            {
                return;
            }

            if (isLocalPlayer)
            {
                m_PlayerInput.enabled = true;
                return;
            }

            // Remote oyuncularin PlayerInput'ini kapatarak cihaz cakismasini onler.
            m_PlayerInput.enabled = false;
        }

        private void ConfigurePhysicsAuthority()
        {
            if (m_Rigidbody == null)
            {
                return;
            }

            if (isServer)
            {
                m_Rigidbody.bodyType = RigidbodyType2D.Dynamic;
                m_Rigidbody.simulated = true;
            }
            else
            {
                m_Rigidbody.bodyType = RigidbodyType2D.Kinematic;
                m_Rigidbody.simulated = true;
                m_Rigidbody.linearVelocity = Vector2.zero;
            }

            m_Rigidbody.freezeRotation = true;
        }

        [Command(channel = Channels.Unreliable)]
        private void CmdSetInput(Vector2 _moveInput, bool _kickPressed)
        {
            m_ServerInput = Vector2.ClampMagnitude(_moveInput, 1f);

            if (m_ServerInput.sqrMagnitude > k_MinDirectionSqrMagnitude)
            {
                m_LastLookDirection = m_ServerInput.normalized;
            }

            if (_kickPressed)
            {
                m_ServerKickRequested = true;
            }
        }

        [Server]
        private void ServerSimulateMovement()
        {
            if (HaxballGameManager.Instance != null && !HaxballGameManager.Instance.CanPlayersMove)
            {
                m_Rigidbody.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 desiredVelocity = m_ServerInput * m_MoveSpeed;
            m_Rigidbody.linearVelocity = Vector2.MoveTowards(m_Rigidbody.linearVelocity, desiredVelocity, m_Acceleration * Time.fixedDeltaTime);

            if (m_Rigidbody.linearVelocity.magnitude > m_MaxSpeed)
            {
                m_Rigidbody.linearVelocity = m_Rigidbody.linearVelocity.normalized * m_MaxSpeed;
            }

            if (m_ServerKickRequested)
            {
                TryKickBall();
                m_ServerKickRequested = false;
            }
        }

        [Server]
        private void TryKickBall()
        {
            if (Time.time < m_NextKickTime)
            {
                return;
            }

            m_NextKickTime = Time.time + m_KickCooldown;

            Collider2D hit = Physics2D.OverlapCircle(transform.position, m_KickRange, m_BallLayer);
            if (hit == null)
            {
                return;
            }

            HaxballBall ball = hit.GetComponent<HaxballBall>();
            if (ball == null)
            {
                return;
            }

            Vector2 direction = ((Vector2)ball.transform.position - m_Rigidbody.position).normalized;
            if (direction.sqrMagnitude < k_MinDirectionSqrMagnitude)
            {
                direction = m_LastLookDirection.sqrMagnitude > k_MinDirectionSqrMagnitude ? m_LastLookDirection : Vector2.right;
            }

            ball.ServerAddImpulse(direction * m_KickForce);
        }

        private void OnTeamChanged(Team _oldTeam, Team _newTeam)
        {
            ApplyTeamColor(_newTeam);
        }

        private void ApplyTeamColor(Team _currentTeam)
        {
            if (m_SpriteRenderer == null)
            {
                return;
            }

            m_SpriteRenderer.color = _currentTeam == Team.Red ? m_RedColor : m_BlueColor;
        }

        #endregion
    }
}