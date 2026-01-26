using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Düşman yolu yönetimi - Waypoint sistemi.
/// Sahneye ekle ve waypoint'leri ayarla.
/// </summary>
public class EnemyPathManager : MonoBehaviour
{
    public static EnemyPathManager Instance { get; private set; }
    
    [Header("Waypoint Sistemi")]
    [Tooltip("Waypoint'ler - düşmanlar bu sırayla gider")]
    [SerializeField] private Transform[] waypoints;
    
    [Tooltip("Tüm düşmanlar bu yolu kullansın mı?")]
#pragma warning disable 0414
    [SerializeField] private bool useGlobalPath = true;
#pragma warning restore 0414
    
    [Header("Görsel")]
    [SerializeField] private bool showPathInEditor = true;
    [SerializeField] private Color pathColor = Color.cyan;
    
    public Transform[] Waypoints => waypoints;
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    
    /// <summary>
    /// Waypoint'leri al.
    /// </summary>
    public Transform[] GetWaypoints()
    {
        return waypoints;
    }
    
    /// <summary>
    /// İlk waypoint'i al.
    /// </summary>
    public Transform GetFirstWaypoint()
    {
        if (waypoints != null && waypoints.Length > 0)
        {
            return waypoints[0];
        }
        return null;
    }
    
    /// <summary>
    /// Son waypoint'i al (EndPoint).
    /// </summary>
    public Transform GetLastWaypoint()
    {
        if (waypoints != null && waypoints.Length > 0)
        {
            return waypoints[waypoints.Length - 1];
        }
        return null;
    }
    
    private void OnDrawGizmos()
    {
        if (!showPathInEditor || waypoints == null || waypoints.Length < 2) return;
        
        Gizmos.color = pathColor;
        
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null) continue;
            
            // Waypoint noktası
            Gizmos.DrawWireSphere(waypoints[i].position, 0.5f);
            
            // Çizgi
            if (i < waypoints.Length - 1 && waypoints[i + 1] != null)
            {
                Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
            }
        }
    }
}
