using System;
using System.Collections;
using UnityEngine;
using Unity.Services.LevelPlay;

/// <summary>
/// Gerenciador central de an�ncios (Unity LevelPlay 9.x).
/// Coloque em um GameObject vazio chamado "AdsManager" na PRIMEIRA cena do jogo.
/// Uso em qualquer script:
///   AdsManager.Instance.MostrarBanner();
///   AdsManager.Instance.MostrarIntersticial(() => { /* continua o jogo */ });
///   AdsManager.Instance.MostrarRecompensado(qtd => { /* entrega o pr�mio */ });
/// </summary>
public class AdsManager : MonoBehaviour
{
    public static AdsManager Instance { get; private set; }

    [Header("Android - Projeto Aula ADS (painel LevelPlay)")]
    [Tooltip("Confira copiando pelo �cone ao lado do nome do app no painel")]
    [SerializeField] string androidAppKey = "28e159a25";
    [SerializeField] string androidBannerId = "cszf2qiwwbptcfy6";
    [SerializeField] string androidInterstitialId = "x5y914q6t3hqnr3m";
    [SerializeField] string androidRewardedId = "6cpzd2fsbs239fxn";

    [Header("iOS (preencher se criar o app iOS no painel)")]
    [SerializeField] string iosAppKey = "";
    [SerializeField] string iosBannerId = "";
    [SerializeField] string iosInterstitialId = "";
    [SerializeField] string iosRewardedId = "";

    [Header("Testes")]
    [Tooltip("Abre a Test Suite do LevelPlay ao iniciar. Desligue antes de publicar!")]
    [SerializeField] bool abrirTestSuite = false;
    [Tooltip("Escreve no Logcat se os adaptadores e depend�ncias est�o corretos")]
    [SerializeField] bool validarIntegracao = true;

    [Header("Banner")]
    [SerializeField] bool mostrarBannerAoCarregar = false;

    public bool Inicializado { get; private set; }
    public bool RecompensadoPronto => recompensado != null && recompensado.IsAdReady();
    public bool IntersticialPronto => intersticial != null && intersticial.IsAdReady();

    LevelPlayBannerAd banner;
    LevelPlayInterstitialAd intersticial;
    LevelPlayRewardedAd recompensado;

    Action aoFecharIntersticial;
    Action<int> aoRecompensar;

    // ---------------------------------------------------------------- Setup

    string AppKey => Plataforma(androidAppKey, iosAppKey);
    string BannerId => Plataforma(androidBannerId, iosBannerId);
    string InterstitialId => Plataforma(androidInterstitialId, iosInterstitialId);
    string RewardedId => Plataforma(androidRewardedId, iosRewardedId);

    static string Plataforma(string android, string ios)
    {
#if UNITY_IOS
        return ios;
#else
        return android;
#endif
    }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
#if UNITY_EDITOR
        Debug.Log("[Ads] An�ncios n�o aparecem no Editor. Teste em um celular Android.");
#endif
        // 1. Privacidade: SEMPRE antes do Init (ver Passo 8 do guia).
        //    App de aula: p�blico geral, n�o direcionado a crian�as.
        // LevelPlayPrivacySettings.SetGDPRConsent(true);
        // LevelPlayPrivacySettings.SetCCPA(false);

        // 2. Test Suite (s� em builds de teste)
        if (abrirTestSuite)
            LevelPlay.SetMetaData("is_test_suite", "enable");

        // 3. Eventos ANTES do Init
        LevelPlay.OnInitSuccess += OnInitSuccess;
        LevelPlay.OnInitFailed += OnInitFailed;

        // 4. Inicializa
        Debug.Log("[Ads] Inicializando LevelPlay...");
        LevelPlay.Init(AppKey);
    }

    void OnInitSuccess(LevelPlayConfiguration config)
    {
        Debug.Log("[Ads] LevelPlay inicializado com sucesso");
        Inicializado = true;

        if (validarIntegracao) LevelPlay.ValidateIntegration();
        if (abrirTestSuite) LevelPlay.LaunchTestSuite();

        CriarBanner();
        CriarIntersticial();
        CriarRecompensado();
    }

    void OnInitFailed(LevelPlayInitError error)
    {
        Debug.LogWarning($"[Ads] Falha ao inicializar: {error}. Nova tentativa em 30 s");
        StartCoroutine(Depois(30f, () => LevelPlay.Init(AppKey)));
    }

    // ---------------------------------------------------------------- Banner

    void CriarBanner()
    {
        var config = new LevelPlayBannerAd.Config.Builder()
            .SetSize(LevelPlayAdSize.BANNER)                    // 320x50
            .SetPosition(LevelPlayBannerPosition.TopCenter)
            .SetDisplayOnLoad(mostrarBannerAoCarregar)
            .SetRespectSafeArea(true)
            .Build();

        banner = new LevelPlayBannerAd(BannerId, config);
        banner.OnAdLoaded += info => Debug.Log("[Ads] Banner carregado");
        banner.OnAdLoadFailed += err => Debug.LogWarning($"[Ads] Banner falhou: {err}");
        banner.OnAdDisplayed += info => Debug.Log("[Ads] Banner exibido");
        banner.LoadAd();
    }

    public void MostrarBanner() => banner?.ShowAd();
    public void EsconderBanner() => banner?.HideAd();

    // ---------------------------------------------------------------- Intersticial

    void CriarIntersticial()
    {
        intersticial = new LevelPlayInterstitialAd(InterstitialId);
        intersticial.OnAdLoaded += info => Debug.Log("[Ads] Intersticial pronto");
        intersticial.OnAdLoadFailed += err =>
        {
            Debug.LogWarning($"[Ads] Intersticial falhou ao carregar: {err}");
            StartCoroutine(Depois(15f, CarregarIntersticial));
        };
        intersticial.OnAdDisplayed += info => Debug.Log("[Ads] Intersticial exibido");
        intersticial.OnAdDisplayFailed += (info, err) =>
        {
            Debug.LogWarning($"[Ads] Intersticial falhou ao exibir: {err}");
            FecharIntersticial();
        };
        intersticial.OnAdClosed += info => FecharIntersticial();
        CarregarIntersticial();
    }

    void CarregarIntersticial() => intersticial.LoadAd();

    /// Chame em pausas naturais (fim de fase, game over).
    /// 'depois' roda quando o an�ncio fecha, ou na hora se n�o houver an�ncio pronto.
    public void MostrarIntersticial(Action depois = null)
    {
        if (IntersticialPronto)
        {
            aoFecharIntersticial = depois;
            PausarJogo(true);
            intersticial.ShowAd();
        }
        else
        {
            Debug.Log("[Ads] Intersticial ainda n�o est� pronto, seguindo o jogo");
            depois?.Invoke();
        }
    }

    void FecharIntersticial()
    {
        PausarJogo(false);
        var acao = aoFecharIntersticial;
        aoFecharIntersticial = null;
        acao?.Invoke();
        CarregarIntersticial();   // deixa o pr�ximo pronto
    }

    // ---------------------------------------------------------------- Recompensado

    void CriarRecompensado()
    {
        recompensado = new LevelPlayRewardedAd(RewardedId);
        recompensado.OnAdLoaded += info => Debug.Log("[Ads] Recompensado pronto");
        recompensado.OnAdLoadFailed += err =>
        {
            Debug.LogWarning($"[Ads] Recompensado falhou ao carregar: {err}");
            StartCoroutine(Depois(15f, CarregarRecompensado));
        };
        recompensado.OnAdDisplayed += info => Debug.Log("[Ads] Recompensado exibido");
        recompensado.OnAdDisplayFailed += (info, err) =>
        {
            Debug.LogWarning($"[Ads] Recompensado falhou ao exibir: {err}");
            FecharRecompensado();
        };
        recompensado.OnAdClosed += info => FecharRecompensado();
        recompensado.OnAdRewarded += (info, reward) =>
        {
            // Pode chegar ANTES ou DEPOIS do OnAdClosed: o pr�mio � dado aqui, sempre.
            Debug.Log($"[Ads] Pr�mio recebido: {reward.Amount} {reward.Name}");
            var acao = aoRecompensar;
            aoRecompensar = null;
            acao?.Invoke(reward.Amount);
        };
        CarregarRecompensado();
    }

    void CarregarRecompensado() => recompensado.LoadAd();

    /// 'premio' recebe o "Reward amount" configurado no painel (ex.: 2 = dobrar moedas).
    public void MostrarRecompensado(Action<int> premio, string placement = null)
    {
        if (!RecompensadoPronto)
        {
            Debug.Log("[Ads] Recompensado ainda n�o est� pronto");
            return;
        }
        if (!string.IsNullOrEmpty(placement) && LevelPlayRewardedAd.IsPlacementCapped(placement))
        {
            Debug.Log($"[Ads] Placement '{placement}' atingiu o limite");
            return;
        }

        aoRecompensar = premio;
        PausarJogo(true);
        if (string.IsNullOrEmpty(placement)) recompensado.ShowAd();
        else recompensado.ShowAd(placement);
    }

    void FecharRecompensado()
    {
        PausarJogo(false);
        CarregarRecompensado();
    }

    // ---------------------------------------------------------------- Utilit�rios

    static void PausarJogo(bool pausar)
    {
        Time.timeScale = pausar ? 0f : 1f;
        AudioListener.pause = pausar;
    }

    static IEnumerator Depois(float segundos, Action acao)
    {
        yield return new WaitForSecondsRealtime(segundos);
        acao?.Invoke();
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        LevelPlay.OnInitSuccess -= OnInitSuccess;
        LevelPlay.OnInitFailed -= OnInitFailed;
        banner?.DestroyAd();
        intersticial?.DestroyAd();
    }
}