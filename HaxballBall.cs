using Mirror;
using UnityEngine;
using UnityEngine.Serialization;

namespace SlainAndSeasoned.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(NetworkIdentity))]
    public class HaxballBall : NetworkBehaviour
    {
        #region Fields

        private const string k_MissingRigidbodyError = "HaxballBall icin Rigidbody2D bulunamadi. Top objesinde Rigidbody2D oldugundan emin olun.";

        [FormerlySerializedAs("maxBallSpeed")]
        [SerializeField] private float m_MaxBallSpeed = 16f;

        private Rigidbody2D m_Rigidbody;
        

        #endregion

        #region Unity Events

        private void Awake()
        {
            CacheReferences();
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            ConfigurePhysicsAuthority();
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ConfigurePhysicsAuthority();
        }

        [ServerCallback]
        private void FixedUpdate()
        {
            if (!EnsureRigidbody())
            {
                return;
            }

            if (m_Rigidbody.linearVelocity.magnitude > m_MaxBallSpeed)
            {
                m_Rigidbody.linearVelocity = m_Rigidbody.linearVelocity.normalized * m_MaxBallSpeed;
            }
        }

        #endregion

        #region Public API

        [Server]
        public void ServerAddImpulse(Vector2 _impulse)
        {
            if (!EnsureRigidbody())
            {
                return;
            }

            m_Rigidbody.AddForce(_impulse, ForceMode2D.Impulse);
        }

        [Server]
        public void ServerResetBall(Vector3 _position)
        {
            if (!EnsureRigidbody())
            {
                return;
            }

            transform.position = _position;
            m_Rigidbody.linearVelocity = Vector2.zero;
            m_Rigidbody.angularVelocity = 0f;
        }

        #endregion

        #region Private Methods

        private void ConfigurePhysicsAuthority()
        {
            if (!EnsureRigidbody())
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

            m_Rigidbody.freezeRotation = false;
        }

        private void CacheReferences()
        {
            if (m_Rigidbody == null)
            {
                m_Rigidbody = GetComponent<Rigidbody2D>();
            }
        }

        private bool EnsureRigidbody()
        {
            CacheReferences();
            if (m_Rigidbody != null)
            {
                return true;
            }

            Debug.LogError(k_MissingRigidbodyError, this);
            return false;
        }

        #endregion
    }
}