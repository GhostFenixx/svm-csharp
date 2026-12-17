#!/usr/bin/env python3
"""
Converts Greed's WPF section views (Greed/UserControls/*.xaml) to Avalonia (GreedAvalonia/Views/*.axaml).

The WPF views are the source of truth upstream; when they change, re-run this script and review the
diff instead of porting by hand:

    python3 GreedAvalonia/tools/convert_wpf_xaml.py            # all views
    python3 GreedAvalonia/tools/convert_wpf_xaml.py PMC Scav   # some views

Text-level rewrite (comments and layout are kept). It only knows the constructs Greed uses; anything
unexpected is reported so it doesn't slip through silently.
Code-behind (.axaml.cs) is not touched: trivial views get a generated one if missing, views with
logic (Items, Scav, CSM, Quests) are ported by hand.
"""
import re
import sys
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
SRC = REPO / "Greed" / "UserControls"
DST = REPO / "GreedAvalonia" / "Views"

# PreviewTextInput handler in WPF code-behind -> InputFilter.Reject value
INPUT_FILTERS = {"NumberValidationTextBox": "Number", "TextValidationTextBox": "PresetName"}

HEADER = (
    '<UserControl xmlns="https://github.com/avaloniaui"\n'
    '             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"\n'
    '             xmlns:fa="using:FluentAvalonia.UI.Controls"\n'
    '             xmlns:g="using:Greed.Controls"\n'
    '             x:Class="{cls}">'
)

CODE_BEHIND = """using Avalonia.Controls;

namespace Greed.UserControls;

public partial class {name} : UserControl
{{
    public {name}()
    {{
        InitializeComponent();
    }}
}}
"""


def convert(text: str, name: str, problems: list) -> str:
    text = text.lstrip("﻿")

    # Root element: replace the whole opening tag
    m = re.search(r"<UserControl\b[^>]*>", text, re.S)
    cls = re.search(r'x:Class="([^"]+)"', m.group(0)).group(1)
    text = text[: m.start()] + HEADER.format(cls=cls) + text[m.end():]

    # ModernWPF NumberBox -> FluentAvalonia FANumberBox (same Header/SmallChange/Minimum/Maximum API)
    text = text.replace("ui:NumberBox", "fa:FANumberBox")

    # Keyed styles -> style classes (see App.axaml)
    text = re.sub(r'Style="\{(?:Static|Dynamic)Resource (\w+)\}"', r'Classes="\1"', text)

    # WPF accepts "auto" sizes and lower-case enum values; Avalonia doesn't
    text = re.sub(r'\s+(Height|Width)="[Aa]uto"', "", text)
    text = re.sub(r'((?:Horizontal|Vertical)(?:Content)?Alignment|Orientation|TextWrapping|Stretch)="([a-z])',
                  lambda mm: f'{mm.group(1)}="{mm.group(2).upper()}', text)

    text = re.sub(r'\bToolTip="', 'ToolTip.Tip="', text)
    text = re.sub(r'\s+Visibility="Visible"', "", text)
    text = re.sub(r'Visibility="Collapsed"', 'IsVisible="False"', text)
    text = re.sub(r'\s+Cursor=""', "", text)
    text = re.sub(r'\s+SelectedValuePath="[^"]*"', "", text)  # only SelectedIndex is bound
    text = re.sub(r'\s+IsInactiveSelectionHighlightEnabled="[^"]*"', "", text)

    # Binding options Avalonia doesn't have / doesn't need
    text = re.sub(r",\s*(UpdateSourceTrigger|ValidatesOnDataErrors|ValidatesOnExceptions)=\w+", "", text)

    # NumberBox values: make the two-way intent explicit
    def two_way(mm):
        b = mm.group(1)
        return mm.group(0) if "Mode=" in b else f'Value="{{Binding {b[len("{Binding "):-1]}, Mode=TwoWay}}"'
    text = re.sub(r'Value="(\{Binding [^}]*\})"', two_way, text)

    # Relative image paths -> resource URIs
    text = re.sub(r'Source="/?(Resources/[^"]+)"', r'Source="avares://Greed/\1"', text)

    # WPF PreviewTextInput validation -> attached filter (tunnelling handler, see Controls/InputFilter.cs)
    def input_filter(mm):
        handler = mm.group(1)
        if handler not in INPUT_FILTERS:
            problems.append(f"{name}: unknown PreviewTextInput handler {handler}")
            return mm.group(0)
        return f'g:InputFilter.Reject="{INPUT_FILTERS[handler]}"'
    text = re.sub(r'PreviewTextInput="(\w+)"', input_filter, text)

    # Our buttons use the Greed button look (scoped by class, see App.axaml)
    text = re.sub(r"<Button(?![\w.])", '<Button Classes="Greed"', text)

    for leftover in ("ui:", "mc:", "d:", "Style.Triggers", "DataTrigger", "{x:Type", "StaticResource",
                     "PreviewTextInput", "Visibility="):
        stripped = re.sub(r"<!--.*?-->", "", text, flags=re.S)
        if leftover in stripped:
            problems.append(f"{name}: '{leftover}' left after conversion")
    return text


def main(names):
    DST.mkdir(parents=True, exist_ok=True)
    sources = sorted(SRC.glob("*.xaml"))
    if names:
        sources = [s for s in sources if s.stem in names]
    problems = []
    for src in sources:
        out = DST / (src.stem + ".axaml")
        out.write_text(convert(src.read_text(encoding="utf-8-sig"), src.stem, problems), encoding="utf-8")
        cs = DST / (src.stem + ".axaml.cs")
        if not cs.exists():
            cs.write_text(CODE_BEHIND.format(name=src.stem), encoding="utf-8")
        print(f"{src.relative_to(REPO)} -> {out.relative_to(REPO)}")
    for p in problems:
        print("WARNING:", p, file=sys.stderr)
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
