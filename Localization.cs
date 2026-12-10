using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace AuraDesktop;

// Portuguese source strings are the keys. Add translations here for new languages.
public static class Localization {
    static readonly Dictionary<string,string> English=new(StringComparer.Ordinal) {
        ["Mostrar painéis"]="Show panels",
        ["Nova categoria"]="New category",
        ["Iniciar com o Windows"]="Start with Windows",
        ["Alternar ícones originais"]="Toggle original desktop icons",
        ["Repor posições padrão"]="Reset panel positions",
        ["Encerrar Aura e restaurar ícones"]="Exit Aura and restore desktop icons",
        ["Fechar Aura e restaurar ícones"]="Exit Aura and restore desktop icons",
        ["Renomear categoria"]="Rename category",
        ["Remover categoria"]="Remove category",
        ["Abrir"]="Open",
        ["Remover do painel (não apaga arquivo)"]="Remove from panel (keeps the file)",
        ["Executável não localizado."]="Executable not found.",
        ["Não foi possível alterar a inicialização: "]="Could not change startup: ",
        ["Mova os atalhos para outra categoria antes de remover este painel. Nenhum arquivo será apagado."]="Move the shortcuts to another category before removing this panel. No files will be deleted.",
        ["Categoria não vazia"]="Category is not empty",
        ["Remover a categoria vazia '{0}'? Nenhum arquivo será apagado."]="Remove the empty category '{0}'? No files will be deleted.",
        ["Não foi possível salvar: "]="Could not save: ",
        ["Os ícones já estão ocultos ou o Explorer não foi localizado. Nenhum ajuste permanente foi feito."]="Desktop icons are already hidden or Windows Explorer was not found. No permanent settings were changed.",
        ["Não foi possível importar o atalho: "]="Could not import the shortcut: ",
        ["O arquivo original não foi encontrado. Se ele foi excluído, restaure-o da lixeira e adicione-o novamente ao Aura."]="The original file was not found. If it was deleted, restore it from the Recycle Bin and add it to Aura again.",
        ["Arquivo não encontrado"]="File not found",
        ["Cancelar"]="Cancel",
        ["Remover"]="Remove",
        ["Entendi"]="OK",
        ["Escolha um nome para o painel."]="Choose a name for the panel.",
        ["Salvar"]="Save",
        ["Ícone do Aura indisponível."]="Aura icon unavailable.",
        ["Área de trabalho"]="Workspace",
        ["Idioma / Language"]="Language / Idioma",
        ["Não foi possível salvar o idioma: "]="Could not save language: ",
    };
    static string language="en";
    public static string Language=>language;
    static string Preference=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AuraDesktop","language.txt");
    static string Normalize(string? value)=>value=="pt-BR"?"pt-BR":"en";
    public static string DefaultLanguage(CultureInfo culture)=>culture.TwoLetterISOLanguageName=="pt"?"pt-BR":"en";
    static string ReadPreference(string path,CultureInfo culture){
        var fallback=DefaultLanguage(culture);
        try{
            if(File.Exists(path)){
                var saved=File.ReadAllText(path).Trim();
                if(saved=="pt-BR"||saved=="en")return saved;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return fallback;
    }
    static void WritePreference(string path,string selected){
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path,selected);
    }
    public static void Load()=>language=ReadPreference(Preference,CultureInfo.CurrentUICulture);
    public static void Select(string value){
        var selected=Normalize(value);
        WritePreference(Preference,selected);
        language=selected;
    }
    public static string T(string portuguese)=>language=="en"&&English.TryGetValue(portuguese,out var translated)?translated:portuguese;
    public static bool Test(){
        var original=language;
        var dir=Path.Combine(Path.GetTempPath(),"AuraLanguageTest-"+Guid.NewGuid().ToString("N"));
        try{
            var path=Path.Combine(dir,"language.txt");
            if(ReadPreference(path,new CultureInfo("pt-BR"))!="pt-BR"||ReadPreference(path,new CultureInfo("fr-FR"))!="en")return false;
            WritePreference(path,"en");
            if(ReadPreference(path,new CultureInfo("pt-BR"))!="en")return false;
            WritePreference(path,"pt-BR");
            if(ReadPreference(path,new CultureInfo("en-US"))!="pt-BR")return false;
            language="en";
            if(T("Nova categoria")!="New category"||T("Cancelar")!="Cancel"||T("Remover categoria")!="Remove category"||!string.Format(T("Remover a categoria vazia '{0}'? Nenhum arquivo será apagado."),"Test").Contains("'Test'"))return false;
            var menu=MenuTheme.Create();
            var item=MenuTheme.Item("Renomear categoria","\uE70F",()=>{});
            menu.Items.Add(item);
            if(!Equals(item.Header,"Rename category"))return false;
            language="pt-BR";MenuTheme.RefreshLabels(menu);
            if(!Equals(item.Header,"Renomear categoria")||T("Nova categoria")!="Nova categoria"||T("Cancelar")!="Cancelar")return false;
            language="en";MenuTheme.RefreshLabels(menu);
            return Equals(item.Header,"Rename category")&&DefaultLanguage(new CultureInfo("pt-BR"))=="pt-BR"&&DefaultLanguage(new CultureInfo("en-US"))=="en";
        }finally{language=original;if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
}
