using Mirror;
using UnityEngine;
using UnityEngine.Serialization;

namespace SlainAndSeasoned.Gameplay
{
    public class GoalTrigger : MonoBehaviour
    {
        #region Fields

        [Tooltip("Bu kale hangi takıma ait? Ornek: Red kale icine top girerse Blue skor alir.")]
        [FormerlySerializedAs("defendedByTeam")]
        [SerializeField] private Team m_DefendedByTeam;

        #endregion

        #region Unity Events

        private void OnTriggerEnter2D(Collider2D _other)
        {
            if (!NetworkServer.active)
            {
                return;
            }

            HaxballBall ball = _other.GetComponent<HaxballBall>();
            if (ball == null || HaxballGameManager.Instance == null)
            {
                return;
            }

            Team scorer = m_DefendedByTeam == Team.Red ? Team.Blue : Team.Red;
            HaxballGameManager.Instance.ServerGoalScored(scorer);
        }

        #endregion
    }
}