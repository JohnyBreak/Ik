using System.Collections;
using System.Collections.Generic;
using Synty.AnimationBaseLocomotion.Samples.InputSystem;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.InputSystem;

public class BattleRig : MonoBehaviour
{
    /*
     мне нужна анимация айдла с оружием
     анимация прицеливания с оружием
     может быть альтернативная анимация для того и другого
     например держать пистолет одной рукой или двумя
     нужна анимация когда прицеливание заблокировано(персонаж уперся в стену)
     при разных условиях разные анимации

     некоторое оружие можно брать в 2 экземплярах, писолеты или узи в обеих руках

     двуручное оружие может покоиться в левой руке, пока в правой одноручное оружие

     для каждого типа оружия может быть своя анимация с разным количеством ригов, констреинтов и вспомогательных объектов
     некоторые анимации могут быть статическими, например айдл анимация просто включается и выключается
     а могут быть и динамические, которые меняются под влиянием показателей, например прицеливание меняется при градусе угла наклона
     думаю, в таком случае нужно 3 разных настройки под области наклона, например смотрим вперед, вниз и вверх, от этого меняется положение рук

     как это организовать ?
     создавать отдельные риги под каждую ситуацию или указать констреинты на ключевые кости,
     создать вспомогательные объекты и сделать какие-нибудь конфиги-профили с настройками положений объектов и прочего ?
     нужны еще двигающиеся анимации, например перезарядка, вытаскивание/убираение оружия в кобуру,
     в общем контекстные анимации, которые можно анимировать кодом,
     например через перемещение позиции констрейнта по заготовленным точкам внутри персонажа
     */
    
    // тут мы будем смотреть мы айдл или целимся это стейт(потом можно сделать отдельные анимации еще и для передвижения с оружием, но пока пофик)
    // и оружие
    // из стейта и оружия будем выбирать нужный профиль и включать его, наверное сделать словарь или дерево, хз
    // как-нибудь закодировать через инты
    // типа флаговая система: айдл это 100, аим это 200, безоружный 0, пистолет 1, пулемет 2 и тд
    // если мы без оружия, то и весь боевой риг выключен(сейчас он называется RightHandRig)
    // надо будет подумать над анимациями передвижения с двуручным оружием(именно нижней части и торса)
    // 
    [SerializeField] private RigOrchestrator _orchestrator;
    [SerializeField] private InputReader _reader;
    [SerializeField] private Rig _battleRig;
    [SerializeField, Min(0f)] private float _transitionDuration = 0.1f;
    //[SerializeField] private uint _testWeaponCode;
    //[SerializeField] private uint _testHandsCode;
    
    private uint _battleCode = 100;// 100 idle, 200 aim
    private uint _weaponCode = 0;// 0 unarmed, 1 pistol etc.
    private uint _handsCode = 1000;// 1000 right arm, 2000 left arm, ?3000 both?
    private Coroutine _coroutine;

    private static Dictionary<uint, string> _map = new Dictionary<uint, string>()
    {
        {1101, "RightPistolIdle"},
        {1201, "RightPistolAim"},
        {2101, "LongShortIdle"},
        {2201, "LongShortAim"},
        {3101, "BothPistolIdle"},
        {3201, "BothPistolAim"},
        {3102, "ShotgunIdle"},
        {3202, "ShotgunAim"}
        
    };
    
    private void Start()
    {
        _reader.onAimActivated += AimActivated;
        _reader.onAimDeactivated += AimDeactivated;
    }

    private void Update()
    {
        if (Keyboard.current[Key.Digit1].wasPressedThisFrame)
        {
            _weaponCode = 0;
            OnCodeUpdate();
        }
        
        if (Keyboard.current[Key.Digit2].wasPressedThisFrame)
        {
            _weaponCode = 1;
            _handsCode = 1000;
            OnCodeUpdate();
        }
        
        if (Keyboard.current[Key.Digit3].wasPressedThisFrame)
        {
            _weaponCode = 2;
            _handsCode = 3000;
            OnCodeUpdate();
        }
        
        if (Keyboard.current[Key.Digit4].wasPressedThisFrame)
        {
            _weaponCode = 1;
            _handsCode = 3000;
            OnCodeUpdate();
        }
        
        if (Keyboard.current[Key.Digit5].wasPressedThisFrame)
        {
            _weaponCode = 1;
            _handsCode = 2000;
            OnCodeUpdate();
        }
    }

    //[ContextMenu("TestWeaponChange")]
    //public void TestWeaponChange()
    //{
    //    _weaponCode = _testWeaponCode;
    //    OnCodeUpdate();
    //}
    //
    //[ContextMenu("TestHandsChange")]
    //public void TestHandsChange()
    //{
    //    _handsCode = _testHandsCode;
    //    OnCodeUpdate();
    //}
    
    private void AimActivated()
    {
        _battleCode = 200;//TODO: constant
        OnCodeUpdate();
    }
    
    private void AimDeactivated()
    {
        _battleCode = 100;//TODO: constant
        OnCodeUpdate();
    }

    private void OnCodeUpdate()
    {
        var currentCode = _battleCode + _weaponCode + _handsCode;
        if (_weaponCode == 0)
        {
            LerpRig(0);
            
            // disable battle rig
            return;
        }
        
        LerpRig(1);
        //activate right(правильный) rig
        //Debug.Log(currentCode);
        if (!_map.TryGetValue(currentCode, out var profileKey))
        {
            Debug.LogError($"Профиль с кодом {currentCode} не зарегистрирован");
            return;
        }

        if (_orchestrator == null)
        {
            Debug.LogError("orchestrator не установлен");
            return;
        }

        _orchestrator.ActivateRig(profileKey);
    }

    private void LerpRig(float weight)
    {
        if (_coroutine != null)
        {
            StopCoroutine(_coroutine);
            _coroutine = null;
        }

        StartCoroutine(LerpConstraintWeight(weight));
    }

    private IEnumerator LerpConstraintWeight(float targetWeight)
    {
        float startWeight = _battleRig.weight;

        if (_transitionDuration <= 0f || Mathf.Approximately(startWeight, targetWeight))
        {
            _battleRig.weight = targetWeight;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < _transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / _transitionDuration);
            _battleRig.weight = Mathf.Lerp(startWeight, targetWeight, t);
            yield return null;
        }

        _battleRig.weight = targetWeight;
    }
    
    private void OnDestroy()
    {
        _reader.onAimActivated -= AimActivated;
        _reader.onAimDeactivated -= AimDeactivated;
    }
}
