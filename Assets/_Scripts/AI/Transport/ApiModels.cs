using System;

[Serializable]
public class ORMessage
{
    public string role;
    public string content;
}

[Serializable]
public class ORResponseFormat { public string type; }

[Serializable]
public class ORRequest
{
    public string model;
    public ORMessage[] messages;
    public ORResponseFormat response_format;
}

[Serializable]
public class ORResponse
{
    public ORChoice[] choices;
}

[Serializable]
public class ORChoice
{
    public ORMessage message;
}