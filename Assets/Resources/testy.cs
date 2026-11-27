using UnityEngine;
using UnityEngine.InputSystem; // 새로운 인풋 시스템 네임스페이스 필수

[RequireComponent(typeof(CharacterController))]
public class testy : MonoBehaviour
{
    private CharacterController _characterController;
    
    [Header("Movement Settings")]
    public float moveSpeed = 5f;

    void Start()
    {
        _characterController = GetComponent<CharacterController>();
    }

    void Update()
    {
        // 1. 키보드가 연결되어 있는지 확인 (안전장치)
        if (Keyboard.current == null) return;

        // 2. 이동할 방향 벡터 초기화
        Vector3 moveDirection = Vector3.zero;

        // 3. W, A, S, D 키가 눌려있는지(isPressed) 각각 확인하여 방향 더하기
        if (Keyboard.current.wKey.isPressed) moveDirection += transform.forward;
        if (Keyboard.current.sKey.isPressed) moveDirection -= transform.forward;
        if (Keyboard.current.dKey.isPressed) moveDirection += transform.right;
        if (Keyboard.current.aKey.isPressed) moveDirection -= transform.right;

        // 4. 입력이 있을 때만 이동 처리 (대각선 이동 시 속도 보정을 위해 normalized 사용)
        if (moveDirection.magnitude > 0.1f)
        {
            _characterController.Move(moveDirection.normalized * moveSpeed * Time.deltaTime);
        }
    }
}