using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BackgroundLock : MonoBehaviour
{
    private Quaternion initialLocalRotation;

    void Start()
    {
        initialLocalRotation = transform.localRotation;
    }

    void LateUpdate()
    {
        transform.localRotation = initialLocalRotation;
    }
}

