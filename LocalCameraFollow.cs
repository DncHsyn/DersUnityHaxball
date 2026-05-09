using UnityEngine;
using UnityEngine.Serialization;

namespace SlainAndSeasoned.Gameplay
{
    public class LocalCameraFollow : MonoBehaviour
    {
        #region Fields

        [FormerlySerializedAs("smoothTime")]
        [SerializeField] private float m_SmoothTime = 0.15f;

        private Transform m_Target;
        private Vector3 m_Velocity;

        #endregion

        #region Unity Events

        private void LateUpdate()
        {
            if (m_Target == null)
            {
                return;
            }

            Vector3 desiredPosition = m_Target.position;
            desiredPosition.z = transform.position.z;

            transform.position = Vector3.SmoothDamp(
                transform.position,
                desiredPosition,
                ref m_Velocity,
                m_SmoothTime
            );
        }

        #endregion

        #region Public API

        public void SetTarget(Transform _newTarget)
        {
            m_Target = _newTarget;
        }

        #endregion
    }
}