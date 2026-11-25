using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace UIToolkitDemo
{
    public class HitVFXDisplayManager : MonoBehaviour
    {

        [Header("Object Pool of Hit VFX")]
        public ObjectPoolBehaviour objectPool;

        public void ShowHitVFX(Transform hitTransform)
        {
            GameObject hitVFXObject = objectPool.GetPooledObject();
            hitVFXObject.transform.SetPositionAndRotation(hitTransform.position, hitTransform.rotation);
            hitVFXObject.SetActive(true);
        }
    }
}
