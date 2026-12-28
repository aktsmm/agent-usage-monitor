# Agent Usage Monitor 0.2.21

Windows 11 x64向けの状態ファイルの軽量化です。配布物は**未署名**です。
SHA256SUMSで資産の整合性を確認し、Windowsの保護機能を有効なまま使用してください。

## 改善

- 取得のたびに全体を書き直す`state.json`が、差分の蓄積で大きくなり続ける問題を直しました。目安の計算が使うのは今週分までなので、直近8日分を残します。それより古い差分は、日別の履歴ファイルに同じ記録があると確認できたものだけを外します。履歴ファイルは書き換えません。
- 作者の実データのコピーでは、差分が約16万件から約2万件、`state.json`が約55MBから約7MBになり、今日と今週の目安は変わりませんでした。
- 確認は起動後の最初の取得の後と、日付（日本時間）が変わったときに行います。初回は過去の日別ファイルを読むため数秒かかります。

**注意**: 古い差分は日別の履歴フォルダだけが持つようになります。履歴フォルダを削除すると、その分は`state.json`から復元できません。0.2.20以前に戻しても、残った状態と履歴はそのまま読めます。

## 検証と限界

合成データの自動テストと、作者の実データのコピーで、整理前後の目安と起動を確認しています。
実機の画面操作・キーボード・スクリーンリーダー操作は未確認です。
日別の履歴ファイルの書き込み量（差分ごとに日別ファイルを書き直す点）は、今回は変えていません。

## English

`state.json`, rewritten after every fetch, no longer keeps growing. Guidance only reads the current week, so the last
8 days of observed deltas stay in the state. Older ones are removed only when the same record is verified in the daily
history files, which are never rewritten by this step. On a copy of the author's data, about 160,000 deltas became about
21,000 and the file went from about 55 MB to 7 MB, with today's and this week's guidance unchanged. The check runs after
the first fetch and when the JST date changes; the first run takes a few seconds.

Older deltas are then held only by the history folder: deleting it cannot be undone from `state.json`. Automated tests
with synthetic data and a copy of the author's data verify this. The installed UI, keyboard and screen-reader operation
have not been verified on a real machine. Binaries are unsigned; verify SHA256SUMS without disabling Windows protection.
