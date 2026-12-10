using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameArch.Editor
{
    /// <summary>
    /// SpriteAtlas V2 자동 생성 및 Addressables 그룹 등록을 위한 레시피 설정 에셋.
    /// 폴더(내부 스프라이트), 프리팹(의존성 스프라이트), 또는 개별 스프라이트/텍스처를 드래그 앤 드롭으로 지정 가능.
    /// </summary>
    [CreateAssetMenu(fileName = "SpriteAtlasAutomationSetting", menuName = "GameArch/Editor/Sprite Atlas Automation Setting")]
    public sealed class SpriteAtlasAutomationSetting : ScriptableObject
    {
        [Serializable]
        public sealed class AtlasRecipe
        {
            [Header("Atlas Output")]
            [Tooltip("생성될 .spriteatlasv2 파일명이며, Addressables 등록 시 주소(Address)로도 사용됩니다.")]
            public string atlasName = "UI_Common";
            [Tooltip("생성된 .spriteatlasv2 에셋을 저장할 프로젝트 내 폴더 경로입니다.")]
            public string outputFolder = "Assets/AddressableResources/Atlases";

            [Header("Sources (Folder / Prefab / Sprite / Texture2D)")]
            [Tooltip("아틀라스에 포함할 원본입니다. 폴더(내부 모든 Sprite), 프리팹(의존 Sprite), 개별 Sprite/Texture2D를 드래그 앤 드롭으로 지정합니다.")]
            public List<Object> sources = new();
            [Tooltip("수집 대상에서 제외할 폴더 목록입니다. 지정한 폴더 및 하위 경로의 스프라이트는 제외됩니다.")]
            public List<DefaultAsset> excludeFolders = new();

            [Header("Addressables (비워두면 어드레서블 등록 생략)")]
            [Tooltip("아틀라스를 등록할 Addressables 그룹 이름입니다. 비워두면 Addressables 등록을 건너뜁니다.")]
            public string addressablesGroupName = "UI";
            [Tooltip("활성화하면 해당 Addressables 그룹의 Bundle Mode를 PackSeparately(에셋별 개별 번들)로 설정합니다.")]
            public bool packSeparatelyInGroup = false;

            [Header("Packing & Texture Settings")]
            [Tooltip("텍스처 필터링 방식입니다. Point(도트/픽셀 아트용), Bilinear(일반 UI/부드러운 보간) 등을 선택하며, Android 포맷(Point=ASTC 4x4, 그 외=ASTC 6x6)에도 반영됩니다. (MipMap 꺼짐 · sRGB 켜짐 · Read/Write 꺼짐 고정)")]
            public FilterMode filterMode = FilterMode.Bilinear;
            [Tooltip("아틀라스 내 스프라이트 사이의 여백(px)입니다. 인접 스프라이트 색상이 번지는 현상(Texture Bleeding)을 막기 위해 2~4를 권장합니다.")]
            [Min(0)] public int padding = 4;
            [Tooltip("투명(Alpha=0) 픽셀의 RGB를 인접 불투명 픽셀 색으로 채워 Bilinear 필터링 시 외곽에 검은/회색 테두리가 생기는 현상을 방지합니다.")]
            public bool enableAlphaDilation = true;
            [Tooltip("생성되는 아틀라스 텍스처 한 페이지의 최대 해상도(px)입니다(예: 1024, 2048, 4096). Android/iOS 플랫폼 오버라이드에 적용됩니다(최소 64).")]
            public int maxTextureSize = 2048;
            [Tooltip("Unity 기본 빌드에 아틀라스를 직접 포함할지 여부입니다. Addressables로 로드한다면 중복 번들·메모리 낭비를 막기 위해 체크 해제(false)를 권장합니다.")]
            public bool includeInBuild = false;
        }

        public List<AtlasRecipe> recipes = new();
    }
}
