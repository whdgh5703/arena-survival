using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ArenaSurvival
{
    // 전투 중간 저장(이어하기)용 데이터. 업그레이드를 고를 때마다 갱신된다.
    [Serializable]
    public class RunSave
    {
        public bool active;
        public int stage;               // 진행 중인 스테이지(0부터)
        public int nextWave;            // 이어서 시작할 웨이브 번호(0부터)
        public int gold;                // 이번 판에 모은 골드
        public List<string> upgrades = new List<string>();
        public int health;
        public int kills;
        public float playTime;
    }

    [Serializable]
    public class SaveData
    {
        public List<ItemInstance> bag = new List<ItemInstance>();
        public List<ItemInstance> equipped = new List<ItemInstance>();   // 부위 순서대로 6칸, 빈칸은 id가 비어 있음
        public int bestWave;
        public int bestKills;
        public float fastestClear;      // 0이면 아직 클리어 기록 없음
        public int clears;
        public int gold;
        public int bagExpansions;       // 가방 확장 횟수 (1번에 +5칸)
        public int stagesUnlocked = 1;  // 열린 스테이지 수
        public List<int> stageBestWave = new List<int>();
        public List<ItemInstance> shopOffers = new List<ItemInstance>();
        public RunSave run = new RunSave();

        public int BestWave(int stage) => stage < stageBestWave.Count ? stageBestWave[stage] : 0;

        public void SetBestWave(int stage, int wave)
        {
            while (stageBestWave.Count <= stage) stageBestWave.Add(0);
            stageBestWave[stage] = Mathf.Max(stageBestWave[stage], wave);
        }
    }

    // 세이브 파일을 JSON으로 읽고 쓴다. (persistentDataPath/save.json)
    public static class SaveSystem
    {
        static SaveData data;

        // 자동 테스트(-smoketest)는 실제 세이브를 건드리지 않도록 별도 파일을 쓴다.
        public static string FilePath => Path.Combine(Application.persistentDataPath,
            Array.IndexOf(Environment.GetCommandLineArgs(), "-smoketest") >= 0 ? "smoke_save.json" : "save.json");

        public static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static void Load()
        {
            try
            {
                data = File.Exists(FilePath) ? JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)) : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Save file could not be read, starting fresh: " + e.Message);
                data = null;
            }
            data ??= new SaveData();
            data.run ??= new RunSave();
            data.stageBestWave ??= new List<int>();
            data.shopOffers ??= new List<ItemInstance>();
            if (data.stagesUnlocked < 1) data.stagesUnlocked = 1;
            // 스테이지가 생기기 전(v1.2 이하) 세이브: 기존 기록은 1스테이지 기록으로 옮기고, 클리어했다면 2스테이지를 연다.
            if (data.stageBestWave.Count == 0 && data.bestWave > 0) data.SetBestWave(0, data.bestWave);
            if (data.clears > 0 && data.stagesUnlocked < 2) data.stagesUnlocked = 2;
        }

        public static void Save()
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
        }

        public static void DeleteFile()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
            data = null;
        }
    }
}
