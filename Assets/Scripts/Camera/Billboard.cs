using UnityEngine;


public class Billboard : MonoBehaviour
{
    
    private Transform _target;

    void Start()
    {
        _target = Camera.main.transform;
    }

    void LateUpdate()
    {
        if (_target == null) 
            return;

        Vector3 direction = transform.position - _target.position;
        direction.x = 0f;

        if (direction.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(direction);
    }

}