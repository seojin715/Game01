using System;
using UnityEngine;

/// <summary>
/// 모두 지우기 이벤트(type "clear")의 설정. LevelPlayer 인스펙터에서 조절한다.
/// 그 시간에 나와 있는 장애물, 발사기, 경고가 연출 없이 바로 사라진다. (LevelPlayer.ClearActive)
/// </summary>
[Serializable]
public class ClearSettings
{
    [Tooltip("모두 사라지는 순간(time) 나는 소리")]
    public ObstacleSound sound = new ObstacleSound();
}
