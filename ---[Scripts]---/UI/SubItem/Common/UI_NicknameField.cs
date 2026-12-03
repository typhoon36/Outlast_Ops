using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Scripts.Contents;

/*
 * File : UI_NicknameField.cs
 * Desc : 실시간 닉네임 검증 필드.
 *         - UI_CustomScene의 외형 선택 패널 하위에 배치한다.
 *         - onValueChanged마다 INicknameValidator로 검증해 배경색/메시지/글자수를 갱신한다.
 *         - 검증 로직 자체는 여기서 들고 있지 않고 INicknameValidator에 위임한다.
 *           (나중에 서버 검증으로 바꿀 때 이 파일은 한 줄만 수정하면 된다.)
 */
namespace Scripts.UI.SubItem
{
    public class UI_NicknameField : UI_Base
    {
        enum GameObjects
        {
            InputField,
            MessageText,
            CharCountText,
            BackgroundImage,
        }

        const int MaxLength = 15;

        static readonly Color ColorNeutral = new Color(0.17f, 0.17f, 0.17f);
        static readonly Color ColorInvalid = new Color(0.85f, 0.28f, 0.28f);
        static readonly Color ColorValid = new Color(0.35f, 0.85f, 0.62f);

        [SerializeField] TMP_InputField _inputField;
        [SerializeField] TextMeshProUGUI _messageText;
        [SerializeField] TextMeshProUGUI _charCountText;
        [SerializeField] Image _backgroundImage;

        INicknameValidator _validator = new LocalNicknameValidator();

        public bool IsValid { get; private set; } = false;
        public string CurrentNickname => _inputField != null ? _inputField.text : string.Empty;

        public override bool Init()
        {
            if (base.Init() == false) return false;

            BindObject(typeof(GameObjects));

            _inputField = GetObject((int)GameObjects.InputField).GetComponent<TMP_InputField>();
            _messageText = GetObject((int)GameObjects.MessageText).GetComponent<TextMeshProUGUI>();
            _charCountText = GetObject((int)GameObjects.CharCountText).GetComponent<TextMeshProUGUI>();
            _backgroundImage = GetObject((int)GameObjects.BackgroundImage).GetComponent<Image>();

            _inputField.characterLimit = MaxLength;
            _inputField.onValueChanged.AddListener(OnValueChanged);

            UpdateVisual(NicknameCheckResult.Empty);
            _charCountText.text = Loc.Format("글자 수: {0}/{1}", 0, MaxLength);

            return true;
        }

        /// <summary>
        /// 현재 닉네임을 입력칸에 채운다(이벤트 발생 없음). 설정 팝업 등에서 초기값 표시용.
        /// </summary>
        public void SetNickname(string nickname)
        {
            Init(); // 바인딩 보장 (이미 초기화됐으면 false 반환 후 무시)

            nickname ??= string.Empty;
            _inputField.SetTextWithoutNotify(nickname);
            _charCountText.text = Loc.Format("글자 수: {0}/{1}", nickname.Length, MaxLength);
            UpdateVisual(NicknameCheckResult.Empty);
        }

        void OnValueChanged(string text)
        {
            _charCountText.text = Loc.Format("글자 수: {0}/{1}", text.Length, MaxLength);

            // 로컬 구현은 즉시 콜백이지만,
            // 시그니처 자체가 비동기라 서버 검증으로 바뀌어도 이 메서드는 수정할 필요가 없다.
            _validator.Check(text, UpdateVisual);
        }

        void UpdateVisual(NicknameCheckResult result)
        {
            IsValid = result == NicknameCheckResult.Available;

            switch (result)
            {
                case NicknameCheckResult.Empty:
                    {
                        _messageText.text = Loc.Get("플레이어 닉네임 입력");
                        _backgroundImage.color = ColorNeutral;
                    }
                    break;

                case NicknameCheckResult.TooShort:
                    {
                        _messageText.text = Loc.Get("닉네임이 너무 짧습니다");
                        _backgroundImage.color = ColorInvalid;
                    }
                    break;

                case NicknameCheckResult.Duplicate:
                    {
                        _messageText.text = Loc.Get("이미 사용 중인 닉네임입니다");
                        _backgroundImage.color = ColorInvalid;
                    }
                    break;

                case NicknameCheckResult.Available:
                    {
                        _messageText.text = Loc.Get("사용할 수 있는 닉네임입니다");
                        _backgroundImage.color = ColorValid;
                    }
                    break;
            }
        }

        /// <summary>
        /// 적용 버튼 클릭 시 호출. 
        /// Empty 상태는 평소엔 메시지를 비워두므로 제출 시점에만 문구를 띄워준다.
        /// </summary>
        public bool ValidateForSubmit()
        {
            if (_inputField.text.Length == 0)
            {
                _messageText.text = Loc.Get("닉네임을 입력해 주세요.");
                _backgroundImage.color = ColorInvalid;
                return false;
            }

            return IsValid;
        }
    }
}