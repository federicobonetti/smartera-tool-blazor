using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;

[Serializable]
public class Paragraph
{
    public string title;
    public string text;

    public Paragraph(string title)
    {
        this.title = title;
    }
    public Paragraph()
    {

    }

}

[Serializable]
public class Card
{
    public string identifier;
    public string ingredient;
    public string title;
    public string icon;
    public string image;
    public string description;
    public string question;
    public List<Paragraph> paragraphs;
    public string other;

    public Card()
    {
        paragraphs = new List<Paragraph>();
    }
}
