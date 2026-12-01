using System.Collections.Generic;

namespace CalmSight
{
    internal class AdviceItem
    {
        public string Group;
        public string Text;

        public AdviceItem(string group, string text)
        {
            Group = group;
            Text = text;
        }
    }

    /// <summary>按游戏类型与晕感症状组合出的具体建议。</summary>
    internal static class Advice
    {
        public static readonly string[] GenreKeys = { "fps", "racing", "world" };
        public static readonly string[] GenreNames = { "第一人称射击", "赛车竞速", "开放世界" };

        public static readonly string[] SymptomKeys = { "eyes", "nausea", "turn", "dizzy", "sweat" };
        public static readonly string[] SymptomNames = { "眼睛胀痛", "恶心想吐", "转视角难受", "头晕头痛", "出冷汗心慌" };

        public static string GenreName(string key)
        {
            for (int i = 0; i < GenreKeys.Length; i++)
            {
                if (GenreKeys[i] == key) return GenreNames[i];
            }
            return GenreNames[0];
        }

        public static List<AdviceItem> Get(string genre, List<string> symptoms)
        {
            var list = new List<AdviceItem>();

            list.Add(new AdviceItem("开始之前",
                "先打开本工具，再启动游戏；把游戏切到「无边框窗口 / 窗口化全屏」，独占全屏会盖住所有遮罩。"));
            list.Add(new AdviceItem("开始之前",
                "第一次使用从 15 分钟开始，适应后再逐步延长，不要一上来就连续玩两小时。"));

            if (genre == "fps") AddFps(list);
            else if (genre == "racing") AddRacing(list);
            else AddWorld(list);

            for (int i = 0; i < symptoms.Count; i++)
            {
                AddSymptom(list, symptoms[i]);
            }

            if (symptoms.Count == 0)
            {
                list.Add(new AdviceItem("通用",
                    "在上方勾选你的晕感症状，可以得到更具体的建议。"));
            }

            return list;
        }

        private static void AddFps(List<AdviceItem> list)
        {
            list.Add(new AdviceItem("游戏内设置", "关闭「动态模糊 / 运动模糊」，拖影是射击游戏里最常见的眩晕来源。"));
            list.Add(new AdviceItem("游戏内设置", "关闭「镜头晃动、走路摆动、受击镜头抖动」，让地平线保持稳定。"));
            list.Add(new AdviceItem("游戏内设置", "关闭「景深、胶片颗粒、色差、镜头光晕」等后处理特效。"));
            list.Add(new AdviceItem("游戏内设置", "视野（FOV）调到 85–95；太窄会放大转身时的画面位移。"));
            list.Add(new AdviceItem("游戏内设置", "关闭冲刺时的「视野拉伸（FOV Kick）」。"));
            list.Add(new AdviceItem("游戏内设置", "鼠标灵敏度降低 20–30%，转身用小幅分段，不要一次甩过去。"));
            list.Add(new AdviceItem("使用本工具", "开启准星（点状），转身时把注意力放在中心点上。"));
            list.Add(new AdviceItem("使用本工具", "暗角强度 40–50%，左右收窄可以再低一些，避免影响索敌。"));
        }

        private static void AddRacing(List<AdviceItem> list)
        {
            list.Add(new AdviceItem("游戏内设置", "优先使用「车尾 / 保险杠」视角；驾驶舱视角的内饰抖动更容易致晕。"));
            list.Add(new AdviceItem("游戏内设置", "关闭「速度线、动态模糊、镜头抖动、碰撞震动」。"));
            list.Add(new AdviceItem("游戏内设置", "关闭第三人称相机的延迟跟随 / 弹性，改为固定跟随。"));
            list.Add(new AdviceItem("游戏内设置", "视野调到 75–85；过宽会让两侧景物飞速流过，加重晕感。"));
            list.Add(new AdviceItem("游戏内设置", "用方向盘或手柄时降低转向灵敏度，避免高速左右甩动。"));
            list.Add(new AdviceItem("游戏内设置", "锁定 60 帧；帧率波动会让速度感忽快忽慢。"));
            list.Add(new AdviceItem("使用本工具", "开启左右两侧收窄（50–70%），直接压掉周边视觉里的高速流动。"));
            list.Add(new AdviceItem("使用本工具", "开启水平参考线，位置放在视野中央略上，给眼睛一个稳定参照。"));
        }

        private static void AddWorld(List<AdviceItem> list)
        {
            list.Add(new AdviceItem("游戏内设置", "关闭「移动时的镜头晃动、跑步摆动、越肩镜头弹性」。"));
            list.Add(new AdviceItem("游戏内设置", "关闭景深与动态模糊，尤其是骑马、开车、滑翔时。"));
            list.Add(new AdviceItem("游戏内设置", "降低相机自动回正速度，避免视角被强行拽回。"));
            list.Add(new AdviceItem("游戏内设置", "第三人称时把相机距离调远一点，减少角色晃动占屏比例。"));
            list.Add(new AdviceItem("游戏内设置", "视野 80–90，兼顾周边信息与画面稳定。"));
            list.Add(new AdviceItem("使用本工具", "开启暗角遮罩 50% 左右，配合呼吸引导使用。"));
            list.Add(new AdviceItem("使用本工具", "快速传送、滑翔、坐骑加速前，先看向屏幕中心的固定物体。"));
        }

        private static void AddSymptom(List<AdviceItem> list, string key)
        {
            if (key == "eyes")
            {
                list.Add(new AdviceItem("眼睛胀痛", "每 20 分钟看向 6 米外 20 秒，让睫状肌放松。"));
                list.Add(new AdviceItem("眼睛胀痛", "房间开灯，屏幕亮度与室内亮度接近，不要在全黑房间里玩。"));
                list.Add(new AdviceItem("眼睛胀痛", "开启暖色柔化 10–20%，减少蓝光刺激。"));
                list.Add(new AdviceItem("眼睛胀痛", "关闭游戏内的高对比度 HDR、强泛光与高亮度准星。"));
                list.Add(new AdviceItem("眼睛胀痛", "有意识地多眨眼；干涩明显时使用人工泪液。"));
            }
            else if (key == "nausea")
            {
                list.Add(new AdviceItem("恶心想吐", "立刻停下，摘下耳机看向远处静止物体，缓慢深呼吸 1–2 分钟。"));
                list.Add(new AdviceItem("恶心想吐", "把暗角强度开到 50% 以上，收窄周边视觉能明显减轻晕动感。"));
                list.Add(new AdviceItem("恶心想吐", "开启呼吸引导，按 5 次/分钟呼吸，节奏比深呼吸更重要。"));
                list.Add(new AdviceItem("恶心想吐", "不要空腹或刚吃饱就玩；可以准备姜糖、薄荷糖。"));
                list.Add(new AdviceItem("恶心想吐", "坐正、屏幕略低于视线、距离 60cm 以上，别躺着玩。"));
                list.Add(new AdviceItem("恶心想吐", "不要硬扛，反复硬撑会形成条件反射，之后一打开游戏就难受。"));
            }
            else if (key == "turn")
            {
                list.Add(new AdviceItem("转视角难受", "把鼠标 / 摇杆灵敏度调低，转身改成小幅度分段完成。"));
                list.Add(new AdviceItem("转视角难受", "开启准星或视线锚点，转身过程中盯住屏幕中心。"));
                list.Add(new AdviceItem("转视角难受", "关闭游戏内的「相机延迟跟随、镜头弹簧、视角惯性」。"));
                list.Add(new AdviceItem("转视角难受", "开着暗角遮罩，减少周边画面流动的干扰。"));
                list.Add(new AdviceItem("转视角难受", "转身时让头部跟着轻微转动，减少眼睛独自追踪画面。"));
            }
            else if (key == "dizzy")
            {
                list.Add(new AdviceItem("头晕头痛", "先确认帧率是否稳定；帧率忽高忽低比低帧率更伤。"));
                list.Add(new AdviceItem("头晕头痛", "降低整体亮度与对比度，开启暖色柔化。"));
                list.Add(new AdviceItem("头晕头痛", "缩短单次时长，20–30 分钟休息 5 分钟。"));
                list.Add(new AdviceItem("头晕头痛", "睡眠不足或疲劳时晕动症会明显加重，状态差就少玩。"));
            }
            else if (key == "sweat")
            {
                list.Add(new AdviceItem("出冷汗心慌", "立即停止，坐下休息，补充一点糖分和水分。"));
                list.Add(new AdviceItem("出冷汗心慌", "症状消退前不要继续，至少间隔 30 分钟。"));
                list.Add(new AdviceItem("出冷汗心慌", "下次游戏把遮罩与呼吸引导都打开，单次时长减半。"));
                list.Add(new AdviceItem("出冷汗心慌", "如果经常出现，建议先咨询医生，排除前庭或其他问题。"));
            }
        }
    }
}
