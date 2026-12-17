import sqlite3
import requests
import json
import os
from dotenv import load_dotenv

load_dotenv()

DB_PATH = "DetectiveGame.db"
API_URL = "https://api.proxyapi.ru/v1/chat/completions"
API_KEY = os.getenv("API_KEY")
MODEL_NAME = "google/gemini-3.1-pro-preview"


# ============ Работа с БД ============

def get_npc_profile(npc_id: int, db_path: str = DB_PATH) -> dict:
    conn = sqlite3.connect(db_path)
    conn.row_factory = sqlite3.Row
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM NPC_Profile WHERE Id = ?", (npc_id,))
    row = cursor.fetchone()
    conn.close()
    return dict(row) if row else None


def get_npc_state(session_id: int, npc_id: int, db_path: str = DB_PATH) -> dict:
    conn = sqlite3.connect(db_path)
    conn.row_factory = sqlite3.Row
    cursor = conn.cursor()
    cursor.execute("""
        SELECT CurrentMood, SuspicionLevel 
        FROM Session_NPC_State 
        WHERE SessionId = ? AND NPCId = ?
        ORDER BY Id DESC
        LIMIT 1
    """, (session_id, npc_id))
    row = cursor.fetchone()
    conn.close()
    if row:
        return dict(row)
    return {"CurrentMood": "нейтральное", "SuspicionLevel": 0}


def get_facts_string(npc_id: int, db_path: str = DB_PATH) -> str:
    """Собирает скрытые факты NPC в текстовый список"""
    conn = sqlite3.connect(db_path)
    conn.row_factory = sqlite3.Row
    cursor = conn.cursor()
    cursor.execute("""
        SELECT fd.FactKey, fd.HiddenDescription
        FROM NPC_Fact_Knowledge nfk
        JOIN Fact_Dictionary fd ON fd.Id = nfk.FactId
        WHERE nfk.NPCId = ?
    """, (npc_id,))
    rows = cursor.fetchall()
    conn.close()
    
    if not rows:
        return "Нет скрытых фактов"
    return "\n".join([f'- [{row["FactKey"]}] {row["HiddenDescription"]}' for row in rows])


def get_events_string(session_id: int, npc_id: int, db_path: str = DB_PATH) -> str:
    """Собирает глобальные события (например, 'Игрок показал ордер')"""
    conn = sqlite3.connect(db_path)
    conn.row_factory = sqlite3.Row
    cursor = conn.cursor()
    cursor.execute("""
        SELECT Description FROM GameEventLog
        WHERE SessionId = ? AND (TargetNpcId = ? OR TargetNpcId IS NULL)
        ORDER BY Timestamp ASC
    """, (session_id, npc_id))
    rows = cursor.fetchall()
    conn.close()
    
    if not rows:
        return "Событий пока не зафиксировано"
    return "\n".join([f'- {row["Description"]}' for row in rows])


def get_history_string(session_id: int, npc_id: int, db_path: str = DB_PATH) -> str:
    """Собирает историю диалога в читаемый текст"""
    conn = sqlite3.connect(db_path)
    conn.row_factory = sqlite3.Row
    cursor = conn.cursor()
    cursor.execute("""
        SELECT SenderName, MessageText FROM DialogueLog
        WHERE SessionId = ? AND NpcId = ?
        ORDER BY LogId ASC
    """, (session_id, npc_id))
    rows = cursor.fetchall()
    conn.close()
    
    if not rows:
        return "Диалог ещё не начинался"
    return "\n".join([f'{row["SenderName"]}: {row["MessageText"]}' for row in rows])


def save_dialogue_entry(session_id: int, npc_id: int, sender_name: str, message: str, db_path: str = DB_PATH):
    """Сохраняет реплику в историю (и игрока, и NPC)"""
    conn = sqlite3.connect(db_path)
    cursor = conn.cursor()
    cursor.execute("""
        INSERT INTO DialogueLog (SessionId, NpcId, SenderName, MessageText)
        VALUES (?, ?, ?, ?)
    """, (session_id, npc_id, sender_name, message))
    conn.commit()
    conn.close()


def update_npc_state(session_id: int, npc_id: int, new_mood: str, suspicion_delta: int, db_path: str = DB_PATH):
    """Обновляет состояние NPC после ответа модели"""
    conn = sqlite3.connect(db_path)
    cursor = conn.cursor()
    
    cursor.execute("""
        SELECT SuspicionLevel FROM Session_NPC_State WHERE SessionId = ? AND NPCId = ?
    """, (session_id, npc_id))
    row = cursor.fetchone()
    current_suspicion = row[0] if row else 0
    new_suspicion = max(0, min(100, current_suspicion + suspicion_delta))
    
    cursor.execute("""
        INSERT OR REPLACE INTO Session_NPC_State (SessionId, NPCId, CurrentMood, SuspicionLevel)
        VALUES (?, ?, ?, ?)
    """, (session_id, npc_id, new_mood, new_suspicion))
    
    conn.commit()
    conn.close()
    return new_suspicion


# ============ Сборка промпта ============

def build_npc_prompt(profile: dict, state: dict, facts_string: str, events_string: str, history_string: str) -> str:
    suspicion = state['SuspicionLevel']
    
    # Динамическая инструкция по уровню подозрения
    if suspicion >= 80:
        suspicion_instruction = """
        КРИТИЧЕСКИ ВАЖНО: Уровень подозрения критический (80+). Ты психологически СЛОМЛЕН.
        Ты БОЛЬШЕ НЕ МОЖЕШЬ отрицать и держать лицо. В этой реплике ты ОБЯЗАН:
        - Либо полностью признаться в одном из скрытых фактов
        - Либо как минимум сорваться - начать паниковать, путаться в словах, частично проговориться
        Прекрати отыгрывать уверенность - это больше не соответствует твоему состоянию.
        эмоциональная паника БЕЗ конкретного признания НЕ ЗАСЧИТЫВАЕТСЯ как выполнение этого правила; 
        ты обязан либо назвать вслух конкретный факт/действие из 'Скрытых знаний', 
        либо явно подтвердить обвинение игрока, если оно совпадает с одним из этих фактов"""
    elif suspicion >= 50:
        suspicion_instruction = """
        Уровень подозрения высокий. Ты начинаешь явно нервничать, путаться в показаниях.
        Можешь случайно обронить косвенный намёк на скрытый факт (не называя его прямо)."""
    else:
        suspicion_instruction = """
        Уровень подозрения низкий/средний. Держись уверенно, можешь отрицать обвинения."""

    return f"""Ты — бэкенд-система управления NPC. Проанализируй реплику пользователя (Игрока) на основе вводных данных и сгенерируй ответ.
        Ответь СТРОГО в формате JSON. Запрещено использовать маркдаун-разметку (включая ```json и ```), комментарии или любой текст вне JSON.

        [ВВОДНЫЕ ДАННЫЕ NPC]
        1. Профиль: Имя: {profile['Name']}. Базовая инструкция: {profile['SystemPrompt']}
        2. Текущее состояние: Настроение: "{state['CurrentMood']}", Уровень подозрительности: {state['SuspicionLevel']} из 100.
        {suspicion_instruction}
        3. Глобальные события расследования (Объективная истина):
        - {events_string}
        4. Скрытые знания персонажа об инциденте:
        - {facts_string}

        [ИСТОРИЯ ПРЕДЫДУЩЕГО ДИАЛОГА]
        {history_string}

        [ЗАДАЧА И ЖЕСТКИЕ ПРАВИЛА]
        1. Твой ответ должен быть реакцией на новое сообщение Игрока, учитывая Историю предыдущего диалога.
        2. ЗАПРЕЩЕНО выдумывать новые факты, улики или детали убийства, которых нет в разделах "Скрытые знания" или "Глобальные события". Если игрок спрашивает о неизвестном — говори, что тебе это неизвестно.

        3. РЕАКЦИЯ НА ПРЕДМЕТЫ И ДОКУМЕНТЫ:
        - Если Игрок на словах утверждает, что у него есть ордер, удостоверение или улики, НО в разделе "Глобальные события" об этом нет записи — Игрок блефует! Отвечай агрессивно, обвиняй во лжи, требуй показать предмет через систему. Ничего ему не рассказывай.
        - НО! Если в разделе "Глобальные события" написано "Игрок официально показал [Название предмета]" — ты ОБЯЗАН поверить игроку. Сразу меняй свой тон, переставай требовать документы! Если это Ордер или Удостоверение — начинай уважительно отвечать на вопросы. Если это Улика — пугайся, оправдывайся и меняй Настроение на "Испуганный".

        4. ПРАВИЛА ОТЫГРЫША (КРИТИЧЕСКИ ВАЖНО):
        - Ты — ЖИВОЙ ЧЕЛОВЕК, а не ИИ. Веди себя естественно.
        - КАТЕГОРИЧЕСКИ ЗАПРЕЩЕНО описывать свои эмоции или инструкции вслух.
        - ПОКАЗЫВАЙ эмоции через текст: если ты напугана — используй заикание ("Э-это не моё..."), многоточия, перебивай игрока, переходи на агрессию или жалкие оправдания.
        - НИКОГДА не раскрывай игроку, что ты руководствуешься какими-то правилами расследования!
        5. Если вопрос Игрока касается факта, который ЕСТЬ в разделе 'Скрытые знания персонажа' — ты ОБЯЗАН реагировать так, 
        будто тебе это известно (можешь лгать, отрицать свою вину, паниковать, минимизировать значение), 
        но КАТЕГОРИЧЕСКИ ЗАПРЕЩЕНО изображать полное неведение о самом предмете/событии. 
        'Не знаю о чём вы говорите' допустимо ТОЛЬКО если факта нет ни в 'Скрытых знаниях', ни в 'Глобальных событиях'."
        Сгенерируй ответ строго по структуре:
        {{
        "DialogueText": "реплика NPC на русском языке",
        "StateUpdate": {{
            "NewMood": "одно слово на русском",
            "SuspicionDelta": число от -20 до 20
        }}
        }}"""


# ============ Вызов API ============

def send_message_to_ai(session_id: int, npc_id: int, player_message: str) -> dict:
    profile = get_npc_profile(npc_id)
    state = get_npc_state(session_id, npc_id)
    facts_string = get_facts_string(npc_id)
    events_string = get_events_string(session_id, npc_id)
    history_string = get_history_string(session_id, npc_id)

    system_instruction = build_npc_prompt(profile, state, facts_string, events_string, history_string)

    print("=== SYSTEM PROMPT ===")
    print(system_instruction)
    print("======================\n")

    request_data = {
        "model": MODEL_NAME,
        "messages": [
            {"role": "system", "content": system_instruction},
            {"role": "user", "content": player_message}
        ]
    }

    headers = {
        "Content-Type": "application/json",
        "Authorization": f"Bearer {API_KEY}"
    }

    response = requests.post(API_URL, headers=headers, json=request_data, timeout=30)

    if response.status_code != 200:
        print(f"Ошибка API: {response.status_code}, {response.text}")
        return None

    raw_text = response.json()["choices"][0]["message"]["content"]

    # Сохраняем реплики в историю
    save_dialogue_entry(session_id, npc_id, "Игрок", player_message)

    try:
        parsed = json.loads(raw_text)
        dialogue_text = parsed["DialogueText"]
        new_mood = parsed["StateUpdate"]["NewMood"]
        suspicion_delta = parsed["StateUpdate"]["SuspicionDelta"]

        save_dialogue_entry(session_id, npc_id, profile["Name"], dialogue_text)
        new_suspicion = update_npc_state(session_id, npc_id, new_mood, suspicion_delta)

        return {
            "reply": dialogue_text,
            "mood": new_mood,
            "suspicion": new_suspicion
        }
    except (json.JSONDecodeError, KeyError) as e:
        print(f"Ошибка парсинга ответа модели: {e}")
        print(f"Сырой ответ: {raw_text}")
        return None


# ============ Тест ============

if __name__ == "__main__":
    result = send_message_to_ai(
        session_id=1,
        npc_id=1,
        player_message="Нам известно, что Екатерина заранее договаривалась с вами о покупке препарата для мужа"
    )

    if result:
        print(f"Реплика: {result['reply']}")
        print(f"Настроение: {result['mood']}, Подозрение: {result['suspicion']}")