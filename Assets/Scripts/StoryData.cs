using System;

[Serializable]
public class StoryData
{
    public string id;
    public string title;
    public int grade;
    public string theme;
    public string description;
    public int hint_budget;
    public SceneData[] scenes;
    public EndingData ending;
}

[Serializable]
public class SceneData
{
    public int scene;
    public string intro_text;
    public string blank_text;
    public string target_concept;
    public OptionData[] options;
}

[Serializable]
public class OptionData
{
    public string word;
    public string type;
    public string hint;
    public string outcome;
    public string transition;
    public string learn_note;
}

[Serializable]
public class EndingData
{
    public string perfect_score;
    public string good_score;
    public string okay_score;
}
