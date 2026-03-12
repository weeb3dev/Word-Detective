using System;
using UnityEngine;

public class AgreementChecker : MonoBehaviour
{
    public event Action<int> OnAgreementReached;
    public event Action OnDisagreement;

    private int _p1Zone = -1;
    private bool _p1Touched;
    private int _p2Zone = -1;
    private bool _p2Touched;
    private bool _hasFired;

    public void SetPlayerZone(int player, int zone, bool isTouched)
    {
        ref int pZone = ref (player == 1 ? ref _p1Zone : ref _p2Zone);
        ref bool pTouched = ref (player == 1 ? ref _p1Touched : ref _p2Touched);

        if (pZone != zone || pTouched != isTouched)
            _hasFired = false;

        pZone = zone;
        pTouched = isTouched;
    }

    public void ClearPlayerZone(int player)
    {
        if (player == 1)
        {
            _p1Zone = -1;
            _p1Touched = false;
        }
        else
        {
            _p2Zone = -1;
            _p2Touched = false;
        }

        _hasFired = false;
    }

    public void Reset()
    {
        _p1Zone = -1;
        _p1Touched = false;
        _p2Zone = -1;
        _p2Touched = false;
        _hasFired = false;
    }

    public (int, int) GetPlayerZones() => (_p1Zone, _p2Zone);

    public void CheckAgreement()
    {
        if (_hasFired) return;
        if (_p1Zone < 0 || _p2Zone < 0) return;
        if (_p1Touched || _p2Touched) return;

        _hasFired = true;

        if (_p1Zone == _p2Zone)
            OnAgreementReached?.Invoke(_p1Zone);
        else
            OnDisagreement?.Invoke();
    }
}
