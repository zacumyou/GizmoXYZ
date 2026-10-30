const fs=require('fs'),path=require('path'),root=path.resolve(__dirname,'..');
const ids=['NextPrompt','CancelNext','SnapTip','SnapFree','NextTip'];
const texts={
'en-US':['Click the next object','Cancel','Axis movement step · Click to change','Free','Confirm and select another object'],
'ko-KR':['다음 오브젝트를 클릭하세요','취소','축 이동 간격 · 클릭하여 변경','자유','확정하고 다른 오브젝트 선택'],
'zh-HANS':['点击下一个物体','取消','轴向移动步长 · 点击更改','自由','确认并选择下一个物体'],
'ja-JP':['次のオブジェクトをクリック','キャンセル','軸移動の間隔 · クリックで変更','自由','確定して次のオブジェクトを選択'],
'es-ES':['Haz clic en el siguiente objeto','Cancelar','Paso de movimiento del eje · Clic para cambiar','Libre','Confirmar y seleccionar el siguiente objeto'],
'fr-FR':['Cliquez sur le prochain objet','Annuler','Pas de déplacement sur un axe · Cliquez pour changer','Libre','Valider et sélectionner le prochain objet'],
'ru-RU':['Нажмите на следующий объект','Отмена','Шаг перемещения по оси · Нажмите для изменения','Свободно','Подтвердить и выбрать следующий объект'],
'it-IT':['Fai clic sul prossimo oggetto','Annulla','Passo di spostamento lungo l’asse · Clic per cambiare','Libero','Conferma e seleziona il prossimo oggetto'],
'de-DE':['Nächstes Objekt anklicken','Abbrechen','Schrittweite entlang der Achse · Zum Ändern klicken','Frei','Bestätigen und nächstes Objekt auswählen']};
const file=path.join(root,'localization/catalog.json'),catalog=JSON.parse(fs.readFileSync(file,'utf8'));
ids.forEach((id,i)=>catalog['GizmoXYZ.Workflow.'+id]={en:texts['en-US'][i],ko:texts['ko-KR'][i]});
fs.writeFileSync(file,JSON.stringify(catalog,null,2)+'\n');
for(const [locale,values]of Object.entries(texts)){
 const file=path.join(root,'lang',locale+'.json'),data=JSON.parse(fs.readFileSync(file,'utf8'));
 ids.forEach((id,i)=>data['GizmoXYZ.Workflow.'+id]=values[i]);fs.writeFileSync(file,JSON.stringify(data,null,2)+'\n');
}
