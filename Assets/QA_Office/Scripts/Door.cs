using UnityEngine;
using System.Collections;

public class Door : MonoBehaviour {
	private Animation anim;
	public float OpenSpeed = 1;
	public float CloseSpeed = 1;
	public bool isAutomatic = false;
	public bool AutoClose = false;
	public bool DoubleSidesOpen = false;
	public string PlayerHeadTag = "MainCamera";
	public string OpenForwardAnimName = "Door_anim";
	public string OpenBackwardAnimName = "DoorBack_anim";
	public float interactionDistance = 2.0f;
	private string _animName;
	private bool inTrigger = false;
	private bool isOpen = false;
	private Vector3 relativePos;
	private Transform _player;
	private bool _isAutoDoorManagedByPlayer = false;

	// Use this for initialization
	void Start () {
		anim = GetComponent<Animation> ();
		if (anim != null && anim.clip != null)
			_animName = anim.clip.name;
		_isAutoDoorManagedByPlayer = gameObject.name.StartsWith("AutoDoor_Floor");
	}
	
	// Update is called once per frame
	void Update () {
		if (TerminalUI.IsOpen) return;
		if (anim == null || string.IsNullOrEmpty(_animName) || _isAutoDoorManagedByPlayer) return;

		if (_player == null) {
			var p = GameObject.FindGameObjectWithTag("Player");
			if (p != null) _player = p.transform;
		}

		bool nearPlayer = inTrigger;
		if (_player != null) {
			float dist = Vector3.Distance(_player.position, transform.position);
			if (dist <= interactionDistance) nearPlayer = true;
			if (isAutomatic) {
				if (dist <= interactionDistance && !isOpen) {
					isOpen = true;
					OpenDoor();
				} else if (dist > interactionDistance + 0.8f && isOpen) {
					isOpen = false;
					CloseDoor();
				}
				return;
			}
		}

		if (nearPlayer) {
			if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame && !isAutomatic) {
				if (DoubleSidesOpen && _player != null) {
					relativePos = gameObject.transform.InverseTransformPoint(_player.position);
					_animName = relativePos.z > 0 ? OpenForwardAnimName : OpenBackwardAnimName;
				}
				if (!isOpen) {
					isOpen = true;
					OpenDoor ();
				} else {
					isOpen = false;
					CloseDoor ();
				}
			}
		}
	}
	void OpenDoor(){
		anim [_animName].speed = 1 * OpenSpeed;
		anim [_animName].normalizedTime = 0;
		anim.Play (_animName);

	}
	void CloseDoor(){
		anim [_animName].speed = -1 * CloseSpeed;
		if (anim [_animName].normalizedTime > 0) {
			anim [_animName].normalizedTime = anim [_animName].normalizedTime;
		} else {
			anim [_animName].normalizedTime = 1;
		}
		anim.Play (_animName);
	}

	void OnTriggerEnter(Collider other){
		if(other.CompareTag(PlayerHeadTag) || other.CompareTag("Player")){
			if(DoubleSidesOpen){
			relativePos = gameObject.transform.InverseTransformPoint (other.transform.position);
			if (relativePos.z > 0) {
				_animName = OpenForwardAnimName;
			} else {
				_animName = OpenBackwardAnimName;
			}
			}
			if (isAutomatic) {
				OpenDoor ();
			}

			inTrigger = true;
		}
	}
	void OnTriggerExit(Collider other){
		if(other.CompareTag(PlayerHeadTag) || other.CompareTag("Player")){
			if (isAutomatic) {
				CloseDoor ();
			} else {
				inTrigger = false;
			}
			if (AutoClose && isOpen) {
				CloseDoor ();
				inTrigger = false;
				isOpen = false;
			}
		}
	}
}
