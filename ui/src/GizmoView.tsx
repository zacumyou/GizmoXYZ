import React, { useState, useEffect } from "react";
import styles from "./gizmo.module.scss";
import globalIcon from "./global.svg";
import localIcon from "./local.svg";
import placeIcon from "./place.svg";
import closeIcon from "./close.svg";
import anarchyIcon from "./anarchy.svg";
import lockIcon from "./lock.svg";
import rotateIcon from "./rotate.svg";
import moveIcon from "./gizmo.svg";
import referenceIcon from "./reference.svg";
import groundIcon from "./ground.svg";
import nextIcon from "./next.svg";
import magnetIcon from "./magnet.svg";
import {format,TextTranslator} from "./text";
export interface GizmoProps {
    nextAvailable?:boolean;
    confirmNext?:boolean;
    awaitingNext?:boolean;
    copyMode?:number;
    repeatState?:string; repeatLines?:string;
    snapStep?:number;
    translate?:TextTranslator;
    shortcuts?:string;
    referenceAvailable?:boolean;
    pickingReference?:boolean;
    referenceName?:string;
    referenceOutline?:string;
    held: boolean;
    local: boolean;
    canPlace: boolean;
    axis: number;
    placed: number;
    projection: string;
    status: string;
    command: (value: string) => void;
    editing?: boolean;
    anarchyAvailable?: boolean;
    anarchyOn?: boolean;
    lockOn?: boolean;
    pivotIndex?: number;
    rotating?: boolean;
    translationOnly?: boolean;
    rings?: string;
    markers?: string;
    ticks?: string;
    renderTooltip?: (text: string, child: React.ReactElement) => React.ReactElement;
}
const colors = ["#f47670", "#8bcd7a", "#69aaf9"], labels = ["X", "Y", "Z"];
function PreviewTooltip({ text, children }: {
    text: string;
    children: React.ReactElement;
}) {
    const [hover, setHover] = useState(false);
    return <div onMouseEnter={() => setHover(true)} onMouseLeave={() => setHover(false)}>{children}{hover && <div role="tooltip" className={styles.previewTooltip}>{text}</div>}</div>;
}
export function GizmoView(p: GizmoProps) {
    const [hoverAxis,setHoverAxis]=useState(-1);
    useEffect(()=>setHoverAxis(-1),[p.held,p.rotating,p.pickingReference]);
    const highlighted=(i:number)=>p.axis>=0?p.axis===i:hoverAxis===i;
    const axisColor=(i:number)=>highlighted(i)?["#ffb1ab","#b9f0a8","#a9d1ff"][i]:colors[i];
    const shortcuts=(p.shortcuts??"T|R|G|Enter|Esc").split("|");
    const keyFor=(command:string)=>shortcuts[["space","rotate","ground","confirm","cancel"].indexOf(command)]??"";
    const t=p.translate??((source:string,...args:unknown[])=>format(source,args));
    if(p.awaitingNext)return <div className={styles.overlay}><div className={styles.nextNotice}>{t("다음 오브젝트를 클릭하세요")}<button className={styles.nextCancel} onClick={()=>p.command("cancel")}>{t("취소")} · Esc</button></div></div>;
    if (!p.held)
        return null;
    const coordinates = p.projection.split(",").map(Number), visible = coordinates.length === 8 && coordinates.every(Number.isFinite);
    const [x, y] = coordinates, scale = window.innerHeight / 1080;
    const ringPoints = (p.rings ?? "").split(",").map(Number);
    const ticks=(p.ticks??"").split(",").map(Number);
    const markers = (p.markers ?? "").split(",").map(Number);
    const freeDragging=p.axis===3&&!p.rotating;
    const left = visible ? x / 100 * window.innerWidth : 24 * scale;
    const top = visible ? y / 100 * window.innerHeight : 220 * scale;
    const tooltip = p.renderTooltip ?? ((text, child) => <PreviewTooltip text={text}>{child}</PreviewTooltip>);
    const button = (icon: string, label: string, tip: string, command: string, extra = "") => <div className={styles.slot} data-arc-size={command === "anarchy" || command === "lock" ? "small" : "normal"}>{tooltip(tip, <button className={`${styles.button} ${extra}`} aria-label={label} aria-disabled={command === "confirm" && !p.canPlace} onClick={() => { if (command !== "confirm" || p.canPlace)
            p.command(command); }}><img className={styles.icon} src={icon} alt=""/>{keyFor(command)&&<span className={styles.keycap} aria-hidden="true">{keyFor(command)}</span>}</button>)}</div>;
    const [count,spacing]=(p.repeatState??'').split(',').map(Number);
    return <div className={styles.overlay}>
    {p.repeatLines&&<svg viewBox='0 0 100 100' preserveAspectRatio='none' style={{position:'absolute',width:'100%',height:'100%',pointerEvents:'none'}}><path d={p.repeatLines} fill='none' stroke='#91dfef' strokeWidth='1.5' vectorEffect='non-scaling-stroke'/></svg>}
    {!freeDragging&&(p.referenceOutline??"").split(";").filter(Boolean).map((line,i)=>{const [ax,ay,bx,by]=line.split(",").map(Number);const dx=(bx-ax)*window.innerWidth,dy=(by-ay)*window.innerHeight;return <div key={`reference-${i}`} className={styles.referenceLine} style={{left:`${ax*100}%`,top:`${ay*100}%`,width:`${Math.hypot(dx,dy)}px`,transform:`rotate(${Math.atan2(dy,dx)*180/Math.PI}deg)`}}/>;})}
    {visible && <div className={styles.origin} style={{ left: `${x}%`, top: `${y}%` }}>
      {!freeDragging&&labels.map((label, i) => {
                if (p.rotating)
                    return <React.Fragment key={label}>{ringPoints.length === 294 && Array.from({ length: 48 }, (_, j) => {
                            const k = i * 98 + j * 2, ax = ringPoints[k], ay = ringPoints[k + 1], dx = ringPoints[k + 2] - ax, dy = ringPoints[k + 3] - ay;
                            return <div key={j} className={styles.axis} style={{ left: `${ax / 10.8}vh`, top: `${ay / 10.8}vh`, width: `${Math.hypot(dx, dy) / 10.8}vh`, height: highlighted(i) ? "4rem" : "2.5rem", backgroundColor: axisColor(i), transform: `rotate(${Math.atan2(dy, dx) * 180 / Math.PI}deg)` }}><div role="button" aria-label={t("{0} 축 회전", label)} className={styles.ringHit} onMouseEnter={()=>setHoverAxis(i)} onMouseLeave={()=>setHoverAxis(-1)} onMouseDown={e => { if (e.button === 0) {
                                e.preventDefault();
                                e.stopPropagation();
                                p.command(`drag:${i}`);
                            } }}/></div>;
                        })}</React.Fragment>;
                const dx = coordinates[2 + i * 2], dy = coordinates[3 + i * 2], length = Math.sqrt(dx * dx + dy * dy), angle = Math.atan2(dy, dx) * 180 / Math.PI;
                return <React.Fragment key={label}>
          <div className={styles.axis} style={{ width: `${length / 10.8}vh`, backgroundColor: axisColor(i), height: highlighted(i) ? "4rem" : "2.5rem", transform: `rotate(${angle}deg)` }}>
            <div className={styles.tip} style={{ borderLeftColor: axisColor(i) }}/>
            <div role="button" aria-label={t("{0} 축 이동", label)} tabIndex={-1} className={styles.hit} onMouseEnter={()=>setHoverAxis(i)} onMouseLeave={()=>setHoverAxis(-1)} onMouseDown={e => { if (e.button === 0) {
                    e.preventDefault();
                    e.stopPropagation();
                    p.command(`drag:${i}`);
                } }}/>
          </div>
          <span className={styles.label} style={{ left: `${dx / 10.8}vh`, top: `${dy / 10.8}vh`, color: axisColor(i) }}>{label}</span>
        </React.Fragment>;
            })}
      {p.rotating&&ticks.length===288&&ticks.every(Number.isFinite)&&Array.from({length:72},(_,index)=>{
        const axis=Math.floor(index/24),k=index*4,ax=ticks[k],ay=ticks[k+1],dx=ticks[k+2]-ax,dy=ticks[k+3]-ay;
        return <div key={`tick-${index}`} data-rotation-tick={axis} className={styles.rotationTick} style={{left:`${ax/10.8}vh`,top:`${ay/10.8}vh`,width:`${Math.hypot(dx,dy)/10.8}vh`,height:highlighted(axis)?"2rem":"1.5rem",backgroundColor:axisColor(axis),transform:`rotate(${Math.atan2(dy,dx)*180/Math.PI}deg)`}}/>;
      })}
      {p.rotating && markers.length === 9 && labels.map((label, i) => <div key={`marker-${label}`} className={styles.ringMarker} style={{ left: `${markers[i * 3] / 10.8}vh`, top: `${markers[i * 3 + 1] / 10.8}vh`, borderLeftColor: axisColor(i), transform: `rotate(${markers[i * 3 + 2]}deg)` }}/>)}
      <div className={styles.center}/>
      {!p.rotating&&!p.pickingReference&&!freeDragging&&<div className={styles.centerHit} role="button" aria-label={t("중심점 드래그 · 자유 이동")} onMouseDown={e=>{if(e.button===0){e.preventDefault();e.stopPropagation();p.command("drag:3");}}}/>}
    </div>}
    {p.pickingReference&&<div className={styles.referencePicker} role="button" aria-label={t("그룹 안의 기준 프롭 클릭")} onMouseDown={e=>{e.preventDefault();e.stopPropagation();if(e.button===0)p.command(`reference:${e.clientX/window.innerWidth},${e.clientY/window.innerHeight}`);}}/>}
    {!freeDragging&&<ArcActions x={left} y={top} scale={scale} onMouseDown={e => e.stopPropagation()} onKeyDown={e => { if (e.key === "Enter")
        e.preventDefault(); }}>
      {button(p.local ? localIcon : globalIcon, t("좌표계 전환"), p.local ? t("Local · 오브젝트 기준 / 클릭 또는 T로 Global") : t("Global · 월드 기준 / 클릭 또는 T로 Local"), "space", p.local ? styles.selected : "")}
      {p.local&&p.referenceAvailable&&button(referenceIcon,t("기준 오브젝트 선택"),p.pickingReference?t("그룹 안의 기준 프롭 클릭"):t("기준 오브젝트 · {0} / 클릭하여 변경",p.referenceName||t("월드 기준")),"reference",`${styles.small} ${p.pickingReference?styles.selected:""}`)}
      {!p.translationOnly&&<div className={styles.modeSlot}>
        {!p.translationOnly&&button(p.rotating ? moveIcon : rotateIcon, p.rotating ? t("위치 조절 전환") : t("회전 전환"), p.rotating ? t("위치 조절 전환 · R / 회전 중 Shift: 15°") : t("회전 전환 · R"), "rotate")}
        {p.rotating && <div className={styles.pivots} role="group" aria-label={t("회전 기준점")}>{[0, 1, 2].map(row => <div className={styles.pivotRow} key={row}>{[0, 1, 2].map(col => { const i = row * 3 + col, label = [t("왼쪽 위"), t("위 중앙"), t("오른쪽 위"), t("왼쪽 중앙"), t("중심"), t("오른쪽 중앙"), t("왼쪽 아래"), t("아래 중앙"), t("오른쪽 아래")][i]; return <div className={styles.pivotSlot} key={i}>{tooltip(t("회전 기준점 · {0}", label), <button className={`${styles.pivotButton} ${(p.pivotIndex ?? 4) === i ? styles.pivotSelected : ""}`} aria-label={t("기준점 {0}", label)} aria-pressed={(p.pivotIndex ?? 4) === i} onClick={() => p.command(`pivot:${i}`)}><span /></button>)}</div>; })}</div>)}</div>}
      </div>}
      {button(groundIcon,t("지면에 붙이기"),t("축 중심을 바로 아래 지면 높이에 맞추기 · G"),"ground")}
      {!!p.copyMode&&<div className={styles.slot}>{tooltip(t("\u001eOptions.OPTION[GizmoXYZ.GizmoXYZ.Mod/Duplicate/binding]|Duplicate\u001f"), <button className={styles.button+" "+(p.copyMode===2?styles.selected:"")} aria-label={t("\u001eOptions.OPTION[GizmoXYZ.GizmoXYZ.Mod/Duplicate/binding]|Duplicate\u001f")} aria-pressed={p.copyMode===2} onClick={()=>p.command("copyMode")}><svg className={styles.icon} viewBox="0 0 24 24" fill="none" stroke="#ffffff" strokeWidth="1.8" strokeLinejoin="round"><path d="M7 16H4V4h12v3"/><rect x="8" y="8" width="12" height="12" rx="2"/><path d="M11 14h6m-3-3v6"/></svg></button>)}</div>}
      {!!p.repeatState&&<div className={styles.slot}><button className={styles.button+" "+(count>1?styles.selected:"")} aria-label="Repeat" aria-pressed={count>1} onClick={()=>p.command("repeat:toggle")}><svg viewBox="0 0 24 24" className={styles.icon} fill="none" stroke="#ffffff" strokeWidth="2"><path d="M3 20V7l2-3 2 3v13m3 0V7l2-3 2 3v13m3 0V7l2-3 2 3v13M7 10h3m4 0h3M7 16h3m4 0h3"/></svg></button>
      {count>1&&<div className={styles.repeatPanel}>{[[spacing+" m","narrower","wider"],["× "+count,"less","more"]].map(([value,down,up])=><div key={down}><button disabled={down==="less"?count<=2:spacing<=0.5} aria-label={down} onClick={()=>p.command("repeat:"+down)}><svg aria-hidden="true" viewBox="0 0 16 16" fill="none" stroke="#ffffff" strokeWidth="1.8" strokeLinecap="round"><path d="M3 8h10"/></svg></button><span>{value}</span><button disabled={up==="more"?count>=16:spacing>=100} aria-label={up} onClick={()=>p.command("repeat:"+up)}><svg aria-hidden="true" viewBox="0 0 16 16" fill="none" stroke="#ffffff" strokeWidth="1.8" strokeLinecap="round"><path d="M3 8h10M8 3v10"/></svg></button></div>)}</div>}</div>}
      {!p.rotating&&<div className={styles.slot} data-arc-size="wide">{tooltip(t("축 이동 간격 · 클릭하여 변경"),<button className={`${styles.button} ${styles.snapButton} ${(p.snapStep??0)>0?styles.selected:""}`} aria-label={t("축 이동 간격 · 클릭하여 변경")} aria-pressed={(p.snapStep??0)>0} onClick={()=>p.command("snap")}><img className={styles.snapIcon} src={magnetIcon} alt=""/><span>{(p.snapStep??0)>0?`${p.snapStep}m`:t("꺼짐")}</span></button>)}</div>}
      <div className={styles.confirmSlot}>
      {button(p.nextAvailable&&p.confirmNext?nextIcon:placeIcon, p.editing ? t("수정 확정") : t("생성 후 계속 배치"), p.nextAvailable&&p.confirmNext?t("확정하고 다른 오브젝트 선택"):p.editing ? (p.canPlace ? t("수정 확정 후 계속 편집 · Enter") : t("수정 확정 · Enter / {0}", p.status)) : p.canPlace ? t("생성 후 계속 배치 · Enter") : t("생성 · Enter / {0}", p.status), "confirm", p.canPlace ? "" : styles.unavailable)}
      {p.nextAvailable&&tooltip(t("확정 후 동작 전환"),<button className={styles.confirmMode} aria-label={t("확정 후 동작 전환")} aria-pressed={!!p.confirmNext} onClick={()=>p.command("confirmMode")}><svg viewBox="0 0 12 12" width="10" height="10" fill="none" stroke="#ededed" strokeWidth="1.5"><path d="m3 4 3 3 3-3"/></svg></button>)}
      </div>
      {button(closeIcon, t("고정 해제"), p.editing ? t("미확정 이동 취소 · Esc") : t("고정 해제 · Esc"), "cancel")}
      {p.anarchyAvailable && button(anarchyIcon, "Anarchy", `Anarchy · ${p.anarchyOn ? t("켜짐") : t("꺼짐")} / ${p.editing ? t("오브젝트 보호") : t("배치 설정")}`, "anarchy", `${styles.small} ${styles.utilitySmall} ${p.anarchyOn ? styles.selected : ""}`)}
      {p.anarchyAvailable && button(lockIcon, "Transform Lock", `Transform Lock · ${p.lockOn ? t("켜짐") : t("꺼짐")}`, "lock", `${styles.small} ${styles.utilitySmall} ${p.lockOn ? styles.selected : ""}`)}
    </ArcActions>}
  </div>;
}


// Position only visible controls, keeping the arc centered above-right of the pivot.
function ArcActions({children,x,y,scale,...events}: React.PropsWithChildren<{x:number;y:number;scale:number;onMouseDown:React.MouseEventHandler<HTMLDivElement>;onKeyDown:React.KeyboardEventHandler<HTMLDivElement>}>) {
    const items=React.Children.toArray(children) as React.ReactElement[];
    const angles=[0];
    for(let i=1;i<items.length;i++) {
        const previous=items[i-1].props["data-arc-size"],current=items[i].props["data-arc-size"];
        angles.push(angles[i-1]+(current==="small"?(previous==="small"?8:10):current==="wide"||previous==="wide"?18:15));
    }
    const start=45-angles[angles.length-1]/2;
    const positions=angles.map(angle=>{const a=(start+angle)*Math.PI/180;return {x:Math.sin(a)*195,y:-Math.cos(a)*195};});
    const minX=Math.min(...positions.map(p=>p.x))-42,maxX=Math.max(...positions.map(p=>p.x))+42;
    const minY=Math.min(...positions.map(p=>p.y))-32,maxY=Math.max(...positions.map(p=>p.y))+76;
    const left=Math.max((12-minX)*scale,Math.min(window.innerWidth-(12+maxX)*scale,x));
    const top=Math.max((12-minY)*scale,Math.min(window.innerHeight-(12+maxY)*scale,y));
    const points=Array.from({length:100},(_,i)=>{const a=(start+angles[angles.length-1]*i/99)*Math.PI/180;return `${220+Math.sin(a)*195},${220-Math.cos(a)*195}`;}).join(" ");
    return <div className={styles.actions} style={{left:`${left}px`,top:`${top}px`}} {...events}>
      <svg className={styles.actionArc} viewBox="0 0 440 440"><polyline points={points} fill="none" stroke="#bed5df" strokeOpacity=".12" strokeWidth="50" strokeLinecap="round"/></svg>
      {items.map((item,i)=><div key={item.key??i} className={styles.arcItem} style={{left:`${positions[i].x}rem`,top:`${positions[i].y}rem`}}>{item}</div>)}
    </div>;
}
