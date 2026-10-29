using UnityEngine;

namespace FlickCity
{
    /// <summary>One body part of a ragdoll; reports hard hits to the slam score.</summary>
    public class RagdollPart : MonoBehaviour
    {
        public Ragdoll owner;

        void OnCollisionEnter(Collision c)
        {
            if (owner != null && c.gameObject.layer != gameObject.layer) owner.AddImpact(c.impulse.magnitude);
        }
    }
}
