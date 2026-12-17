using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;

public class MarkupFile
{
    public bool boxOpen;
    public bool groupOpen; // REPORT-1: an ingredient box that holds its instances
    protected string fileContent;
    public string FileContent { get { return fileContent; } }


    public virtual void AddHeader(string content, int level = 1)
    {
    }
    public virtual void OpenBox()
    {
        if (boxOpen)
        {
            CloseBox();
        }
        boxOpen = true;
    }
    public virtual void AddParagraph(string header, string content)
    {
    }
    public virtual void CloseBox()
    {
        boxOpen = false;
        groupOpen = false;
    }
    public virtual void OpenGroup(string header, Color? color)
    {
        OpenBox();
        groupOpen = true;
    }
    public virtual void CloseGroup()
    {
        if (groupOpen)
            CloseBox();
    }
    // REPORT-3: a paragraph whose box stays open (e.g. for a session's stakeholder chips).
    public virtual void OpenParagraphBox(string header, string content)
    {
        CloseBox();
        OpenBox();
    }
    public virtual void AddLine(string content, bool bold, int size = 12)
    {
    }

    public virtual void AddSeparator()
    {

    }
    public virtual void AddChip(string content) { }
    public virtual void AddCheckbox() { }

    public virtual void FinalizeFile()
    {
        
    }

    public virtual void AddImage(string imageIdentifier)
    {

    }
}

public class HTMLFile : MarkupFile
{
    string bodyStyle = "body { " +
        "font-family: verdana; " +
        "margin: 0; " +
        "padding: 0; " +
        "}";
    string pageWrapperStyle = ".page-wrapper { " +
        "padding: 0 40px; " +
        "}";
    string titleSectionStyle = ".section-title { " +
        "margin-bottom: 5px; " +
        "margin-top: 20px;" +
        "}";
    string badgeChipStyle = ".chip {" +
        "display: inline-block;" +
        "padding: 5px 10px;" +
        "border-radius: 20px;" +
        "background-color: #replace;" +
        "color: white;" +
        "font-size: 14px;" +
        "margin: 4px;" +
        "font-family: sans-serif;" +
        "print-color-adjust: exact;" +
        "-webkit-print-color-adjust: exact;" +
        "color-adjust: exact;" +
        "}";
    string infoBoxStyle = ".info-box { " +
        "background-color: #f2f2f2; " +
        "border-radius: 8px; " +
        "padding: 10px 15px; " +
        "margin-bottom: 15px; " +
        "width: 100%; " +
        "box-sizing: border-box; -webkit-print-color-adjust: exact; print-color-adjust: exact;" +
        "break-inside: avoid; page-break-inside: avoid;" +
        "}" +
        // REPORT-1: ingredient boxes may span pages; their items and headings do not split.
        ".info-box.group { break-inside: auto; page-break-inside: auto; border-left: 6px solid #999999; }" +
        ".info-item { background-color: #ffffff; border-radius: 6px; padding: 6px 12px; margin: 8px 0; " +
        "break-inside: avoid; page-break-inside: avoid; -webkit-print-color-adjust: exact; print-color-adjust: exact; }" +
        "h1, h2, h3, h4, h5, h6 { break-after: avoid; page-break-after: avoid; }" +
        // REPORT-5: title > section > box > instance, none smaller than body text.
        "h1 { font-size: 26px; } h2 { font-size: 21px; } h3 { font-size: 18px; } h4 { font-size: 16px; }";
    string checkBoxStyle = ".checkbox-label {" +
        "display: flex;" +
        "align-items: center;" +
        "margin-bottom: 10px;" +
        "font-size: 14px;" +
        "}" +
        "input[type=\"checkbox\"] {" +
        "width: 16px;" +
        "height: 16px;" +
        "margin-right: 8px;" +
        "}";
    string separatorStyle = "hr { " +
        "border: none; " +
        "height: 3px; " +
        "background-color: #8058FF; " +
        "width: 100%; " +
        "margin: 0 0 15px 0; " +
        "-webkit-print-color-adjust: exact; print-color-adjust: exact; " +
        "}";
    string printingInfo = "@media print { " +
        ".info-box { " +
        "background-color: #f2f2f2 !important; " +
        "} " +
        "hr { " +
        "background-color: #8058FF !important; " +
        "} " +
        "input[type = \"checkbox\"] {"+       
        "-webkit-print-color-adjust: exact;"+
        "print-color-adjust: exact;"+
        "}"+
        ".chip {" +
        "box-shadow: none;" +
        "}"+
        "}";
    // Report text comes from user-editable fields and is written into a same-origin
    // iframe (LibPDFBlob.jslib): encode everything, then re-allow only the simple
    // formatting tags that TextMeshPro texts use.
    private static readonly string[] AllowedTags = { "br", "b", "/b", "i", "/i", "u", "/u" };

    private static string Html(string text)
    {
        string encoded = WebUtility.HtmlEncode(text ?? string.Empty);
        foreach (string tag in AllowedTags)
            encoded = encoded.Replace($"&lt;{tag}&gt;", $"<{tag}>");
        // REPORT-1: keep the line breaks users type in descriptions.
        return encoded.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "<br>");
    }

    public override void AddHeader(string content, int level)
    {
        if (string.IsNullOrWhiteSpace(content)) // REPORT-1: no lone headings, no trailing colon
            return;
        fileContent += $"<h{level}><b>{Html(content)}</b></h{level}>";
    }
    public override void OpenBox()
    {
        if (!boxOpen)
        {
            base.OpenBox();
            fileContent += $"<div class=\"info-box\">";
        }
    }
    public override void AddParagraph(string header,string content)
    {
        if (groupOpen) // REPORT-1: an instance inside its ingredient's box
        {
            fileContent += "<div class=\"info-item\">";
            AddHeader(header, 4); // REPORT-5: below its ingredient (h3)
            AddText(content);
            fileContent += "</div>";
            return;
        }
        CloseBox();
        OpenBox();
        AddHeader(header, 3);
        AddText(content);
        CloseBox();
    }
    private void AddText(string content)
    {
        if (!string.IsNullOrWhiteSpace(content))
            fileContent += $"<p>{Html(content)}</p>";
    }
    public override void OpenParagraphBox(string header, string content)
    {
        CloseBox();
        OpenBox();
        AddHeader(header, 3);
        AddText(content);
    }
    public override void OpenGroup(string header, Color? color)
    {
        CloseBox();
        boxOpen = true;
        groupOpen = true;
        string border = color.HasValue ? $" style=\"border-left-color: #{UnityEngine.ColorUtility.ToHtmlStringRGB(color.Value)};\"" : "";
        fileContent += $"<div class=\"info-box group\"{border}>";
        AddHeader(header, 3);
    }
    public override void AddImage(string imageIdentifier)
    {
        // REPORT-3: smaller, centred screenshot.
        fileContent += $"<img src=\"{Html(imageIdentifier)}\" style=\"display:block; max-width:40%; height:auto; margin:12px auto;\" />";
    }
    public override void CloseBox()
    {
        if (boxOpen)
        {
            base.CloseBox();
            fileContent += $"</div>";
        }
    }
    public override void AddLine(string content, bool bold, int size)
    {
        string newString;
        if (bold)
            newString = $"<b>{Html(content)}</b>";
        else
            newString = Html(content);
        fileContent += $"<p style=\"font-size: {size}px;\">{newString}</p>";
    }

    public override void AddSeparator()
    {
        fileContent += "<hr>";
    }
    public override void AddCheckbox()
    {
        fileContent += "<label class=\"checkbox-label\"> <input type =\"checkbox\" checked disabled> </label>";
    }
    public override void AddChip(string content)
    {
        fileContent += $"<div class=\"chip\">{Html(content)}</div>";
    }

    // SESAM-D20: shared by the SIP report and the SESAM final report. WebGL: browser print dialog
    // (Save as PDF). Elsewhere: a self-contained HTML file opened in the default browser (REPORT-2).

    // REPORT-4: the user's UI language for <html lang>; "en" when unknown.
    public static string GetLanguageCode()
    {
        string language = SaveManager.currentSession?.userPreferences?.language;
        if (string.IsNullOrEmpty(language) || language.Length > 8)
            return "en";
        foreach (char c in language)
        {
            if (!char.IsLetter(c) && c != '-')
                return "en";
        }
        return language.ToLowerInvariant();
    }

    // REPORT-2: replaces the image placeholder with the screenshot as a data URI.
    public static string EmbedImage(string html, string imageIdentifier, byte[] imageData)
    {
        if (string.IsNullOrEmpty(html) || string.IsNullOrEmpty(imageIdentifier) || imageData == null || imageData.Length == 0)
            return html;
        return html.Replace(imageIdentifier, "data:image/jpeg;base64," + Convert.ToBase64String(imageData));
    }

    // REPORT-2: "<SIP title>_report.html" with characters that are invalid in file names replaced.
    public static string GetReportFileName(string title)
    {
        string name = string.IsNullOrWhiteSpace(title) ? "" : title.Trim();
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return string.IsNullOrWhiteSpace(name) ? "report.html" : name + "_report.html";
    }

    public override void FinalizeFile()
    {
        string style = bodyStyle + pageWrapperStyle + badgeChipStyle.Replace("#replace", "#"+UnityEngine.ColorUtility.ToHtmlStringRGBA(UIManager.GetColor("purple"))) + titleSectionStyle + infoBoxStyle + checkBoxStyle + separatorStyle + printingInfo;
        // REPORT-1: browsers use the title as the default PDF file name and in the print header.
        string title = SaveManager.currentSIP?.GetTitle();
        if (string.IsNullOrWhiteSpace(title))
            title = Localization.CapGet("sip_report"); // I18N-5
        string head = $"<!DOCTYPE html>\r\n<html lang=\"{GetLanguageCode()}\">\r\n<head>\r\n  <meta charset=\"utf-8\">\r\n  <title>{WebUtility.HtmlEncode(title)}</title>\r\n<style>{style}</style>\r\n</head>\r\n<body><div class=\"page-wrapper\">";
        string tail = "</div>\r\n</body>\r\n</html>";
        fileContent = head + fileContent + tail;
    }
}
