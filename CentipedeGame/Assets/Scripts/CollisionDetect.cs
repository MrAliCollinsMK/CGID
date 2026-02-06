using UnityEngine;
using System.Collections;

public class CollisionDetect : MonoBehaviour 
{
	void OnTriggerEnter(Collider other) 
	{
		if (BaseGame.Instance != null) 
		{
			BaseGame.Instance.HandleHit( this.gameObject , other.gameObject );
		}
	}
}
 